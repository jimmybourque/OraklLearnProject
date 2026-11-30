using JbtiEvolution.OraklLearn.Connectors.AzureBlob;
using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.RevisionProject.Core.Mentions;
using JbtiEvolution.OraklLearn.RevisionProject.Core.Models;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Configuring;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Diagnostics;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.RevisionProject.Core.Reviewing
{
    public class RevisionProjectManager
    {
        private readonly AzBlobStorage _projectStorage;
        private readonly AzBlobStorage _catalogStorage;
        private readonly AzBlobStorage _profileStorage;
        private readonly UserProfile _userProfile;
        private readonly RevisionProjectUserProfile _projectProfile;
        private readonly RevisionSettings _revisionSettings;
        private readonly ExamManagerSettings _settings;
        private readonly MentionGenerator _mentions = new();

        public RevisionProjectManager(AzBlobStorage projectStorage, AzBlobStorage catalogStorage,
            UserProfile userProfile, ExamManagerSettings settings, RevisionSettings revisionSettings,
            AzBlobStorage profileStorage)
        {
            _projectStorage = projectStorage ?? throw new ArgumentNullException(nameof(projectStorage));
            _catalogStorage = catalogStorage ?? throw new ArgumentNullException(nameof(catalogStorage));
            _profileStorage = profileStorage ?? throw new ArgumentNullException(nameof(profileStorage));

            _userProfile = userProfile ?? throw new ArgumentNullException(nameof(userProfile));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _revisionSettings = revisionSettings ?? throw new ArgumentNullException(nameof(revisionSettings));

            _projectProfile = ReadOrCreateRevisionProfile();
        }


        /// <summary>
        /// Get all revision projects associated with the user profile.
        /// </summary>
        public bool GetProjects(out RevisionProjectCollection? collection, out ValidationMessage? error)
        {
            RevisionProjectCollection lcollection = new();
            lcollection.MaxExamsCountPolicy = _settings.MaxExamsCountPolicy;

            _projectProfile.RevisionProjects.Reverse();

            object locker = new();
            bool hasFailed = false;
            ValidationMessage? lerror = null;

            Parallel.ForEach(_projectProfile.RevisionProjects, rp =>
            {
                if (!CanLoadProject(rp.Id, out RevisionProjectItem? projectItem, out ValidationMessage? valError))
                {
                    hasFailed = true;
                    return;
                }

                // Remove the question details when the collection is returned.
                if (projectItem!.Sessions.LastOrDefault() != null)
                {
                    var item = projectItem!.Sessions.Last();
                    item.QuestionsBlock = null;
                    item.UnifiedQuestionSet = null;
                }

                // Build the list of recommended chapters for review.
                List<ChapterReviewBookItem> reviewChapters;
                List<ChapterMasteryItem> masteryChapters;

                (reviewChapters, masteryChapters) = ReviewingHelper.GenerateRecommendations(projectItem);
                projectItem.ReviewChapters = reviewChapters;

                lock (locker)
                    lcollection.Items.Add(projectItem);
            });

            Debug.WriteLine(">>>> GetProjects");
            collection = lcollection;
            error = lerror;
            return !hasFailed;
        }


        /// <summary>
        /// Create a new project revision for the user and update the user's profile.
        /// </summary>
        public bool CanCreateProject(string name, int effortLevel, List<Guid> eids,
            out Guid? projectId, out ValidationMessage? error)
        {
            projectId = null;
            LogTracer tracer = new();
            int levelCount = _revisionSettings.EffortLevels.Length;

            if (!ValidationHelper.IsValidProjectName(name, out error)
                || !ValidationHelper.IsValidEffortLevel(effortLevel, levelCount, out error)
                || !ValidationHelper.IsValidEidList(eids, _settings.MaxExamsCountPolicy, out error)
                || !CanLoadExams(eids, out List<RevisionProjectItemExam> definitions,
                        out List<ExamScores> scores, out error))
                return false;

            // Create the new project with a capture of exam definitions.
            RevisionProjectItem project = new()
            {
                Id = Guid.NewGuid(),
                Name = name,
                Date = DateTime.Now,
                Exams = definitions,
                AnswerWeights = scores,
                EffortLevel = effortLevel
            };


            // Create a time series for each question
            for (int ei = 0; ei < project.Exams.Count; ei++)
                for (int qi = 0; qi < project.Exams[ei].Questions.Count; qi++)
                    project.QuestionsKpi.Add(new RevisionQuestionKpi() { ExamIndex = ei, QuestionIndex = qi });

            if (!CanLoadBooks(project!, out List<RevisionBookHolder> books, out error))
                return false;

            project.Books = books;

            // Save the new revision project
            if (!CanSaveProject(project, out error))
                return false;

            // Update the user profile with the new project
            _projectProfile.RevisionProjects.Add(new RevisionProjectProfileItem()
            {
                Id = project.Id,
                Name = name,
                SessionEnabled = false,
                Exams = project.Exams.Select(e => new RevisionProjectProfileExamItem()
                {
                    Title = e.Title,
                    Date = e.Date
                }).ToList()
            });

            if (!CanSaveRevisionProfile(out error))
            {
                // Attempt to roll back the project...
                if (!CanDeleteProject(project.Id, out error))
                    // If it fails, the file will remain in storage but will no longer be associated with the profile.
                    Console.WriteLine($"{_userProfile.UserId} - {error!.Code} - {error.Message}");

                return false;
            }

            // Add an event to the user's profile indicating the new project.
            string message = string.Format(RevisionProjectMessages.EventCreatedRevisionProject, project.Name, project.Id);
            AddProfileEvent(message);

            projectId = project.Id;
            Debug.WriteLine(">>>> CanCreateProject");
            return true;
        }


        /// <summary>
        /// Delete the user's project revision and update their profile.
        /// </summary>
        public bool DeleteProject(Guid projectId, out ValidationMessage? error)
        {
            var project = _projectProfile.RevisionProjects.FirstOrDefault(rp => rp.Id == projectId);

            // Update the user profile without the project to be deleted.
            _projectProfile.RevisionProjects = _projectProfile.RevisionProjects.Where(rp => rp.Id != projectId).ToList();

            if (!CanSaveRevisionProfile(out error))
                return false;

            // Attempt to delete the project...
            if (!CanDeleteProject(projectId, out error))
                // If it fails, the file will remain in storage but will no longer be associated with the profile.
                Console.WriteLine($"{_userProfile.UserId} - {error!.Code} - {error.Message}");


            // Add an event to the user's profile indicating that the project has been deleted.
            if (project != null) // This is just a safety check; the project should not be null at this point.
            {
                string message = string.Format(RevisionProjectMessages.EventDeletedRevisionProject, project.Name, project.Id);
                AddProfileEvent(message);
            }

            Debug.WriteLine(">>>> DeleteProject");
            return true;
        }


        private bool CanReadProfileWithETag(string storageId, out UserProfile? profile, out string? etag)
        {
            profile = null;
            etag = null;
            var tracer = new LogTracer();

            ETagJsonStorage? readResult = _profileStorage.ReadJsonWithETag(tracer, storageId);

            if (readResult == null || readResult.Json == null)
                return false;

            profile = JsonTool.To<UserProfile>(readResult.Json)!;
            etag = readResult.ETag;

            return true;
        }

        /// <summary>
        /// Load the profile with eTag and add an event and save it to the storage with eTag.
        /// </summary>
        private void AddProfileEvent(string message)
        {
            LogTracer tracer = new();
            string storageId = new ProfileIdentity(_userProfile.TenantId, _userProfile.ObjectId).StorageId;

            // Load the profile with eTag
            if (CanReadProfileWithETag(storageId, out UserProfile? profile, out string? etag))
            {
                // Add an event to the user's profile
                profile!.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.Now,
                    ConfirmedDate = DateTime.Now,
                    TransactionId = Guid.NewGuid(),
                    Message = message
                });

                string json = JsonTool.From(profile);

                // Save the profile with eTag
                if (_profileStorage.WriteJsonIfMatch(tracer, storageId, json, etag) != null)
                    return;
            }

            Console.WriteLine(new
            {
                userId = _projectProfile.UserId,
                error = "Failed to add profile event: RevisionProject",
                message,
                scope = "RevisionProject"
            });
        }

        /// <summary>
        /// The user creates a new revision session for the specified project.
        /// </summary>
        public bool CanStartSession(Guid projectId,
            out RevisionSession? session, out ValidationMessage? error)
        {
            static int Round5(double number) => (int)(Math.Round(number / 5.0) * 5);
            session = null;

            if (!CanLoadProject(projectId, out RevisionProjectItem? projectItem, out error))
                return false;


            var profileProjectItem = _projectProfile.RevisionProjects.FirstOrDefault(rp => rp.Id == projectId);
            if (profileProjectItem == null)
            {
                error = new(RevisionProjectCodes.ProjectIdNotBoundOrNotExist1,
                    RevisionProjectMessages.ProjectIdNotBoundOrNotExist);
                return false;
            }

            if (profileProjectItem.SessionEnabled)
            {
                error = new(RevisionProjectCodes.ProjectAlreadyHasActiveSession,
                    RevisionProjectMessages.ProjectAlreadyHasActiveSession);
                return false;
            }


            session = new()
            {
                Id = Guid.NewGuid(),
                IsActive = true,
                StartedDate = DateTime.Now
            };

            profileProjectItem.SessionEnabled = true;
            projectItem!.Sessions.Add(session);


            // Build and shuffle the question set
            // > Determine the set of questions rounded to 5 and according to the effort level
            double ratio = _revisionSettings.EffortLevels[projectItem.EffortLevel - 1].Ratio;
            int max = _revisionSettings.EffortLevels[projectItem.EffortLevel - 1].Max;
            int maxCount = projectItem.QuestionsKpi.Count;
            int count = Math.Max(max, Round5(maxCount * ratio));

            GRAD.BuildQuestionSet(projectItem, session, count);


            // Save the new revision project
            if (!CanSaveProject(projectItem, out error))
                return false;

            if (!CanSaveRevisionProfile(out error))
            {
                // Attempt to roll back the created session
                projectItem.Sessions.Remove(projectItem.Sessions.Last());
                if (!CanSaveProject(projectItem, out ValidationMessage? rbError))
                    error!.Message = $"1. {error.Message}. 2. {rbError!.Message}";

                return false;
            }

            Debug.WriteLine(">>>> CanStartSession");
            return true;
        }


        /// <summary>
        /// The user terminates the revision session for the specified project.
        /// </summary>
        public bool CanTerminateSession(Guid projectId, Guid sessionId,
            out RevisionSession? session, out ValidationMessage? error)
        {
            session = null;

            if (!CanLoadSessionEnabledData(projectId, out RevisionProjectItem? projectItem,
                out RevisionProjectProfileItem? profileProjectItem, out error))
                return false;

            session = projectItem!.Sessions.Last();
            if (session.Id != sessionId)
            {
                error = new(RevisionProjectCodes.ActiveSessionNotMatchId,
                    RevisionProjectMessages.ActiveSessionNotMatchId);
                return false;
            }


            profileProjectItem!.SessionEnabled = false;

            if (!UpdateEndOfSession(session!, projectItem!, profileProjectItem!, out error))
                return false;

            Debug.WriteLine(">>>> CanTerminateSession");
            return true;
        }


        /// <summary>
        /// Return the active revision session of the project.
        /// </summary>
        public bool CanGetActiveSession(Guid projectId, Guid sessionId,
            out RevisionSession? session, out ValidationMessage? error)
        {
            session = null;

            if (!CanLoadSessionEnabledData(projectId, out RevisionProjectItem? projectItem,
                out RevisionProjectProfileItem? profileProjectItem, out error))
                return false;

            session = projectItem!.Sessions.Last();
            session.QuestionsBlock = GRAD.NextBlock([], session, projectItem, _revisionSettings.BlockSize);


            // Save the new revision project
            bool result = true;

            if (!CanSaveProject(projectItem!, out error))
                result = false;

            Debug.WriteLine(">>>> CanGetActiveSession");
            return result;
        }


        /// <summary>
        /// Returns the list of chapters to be reviewed by the user based on the practice session results.
        /// </summary>
        public bool CanSummarizeReviewing(Guid projectId, out ReviewingPlan? plan, out ValidationMessage? error)
        {
            plan = null;

            if (!CanLoadData(projectId, out RevisionProjectItem? projectItem, out _, out error))
                return false;

            // At least one ended session must be finished to create recommendations.
            if ((projectItem?.Sessions?.Count ?? 0) < 1)
            {
                error = new ValidationMessage(RevisionProjectCodes.MissingEndedSession, RevisionProjectMessages.MissingEndedSession);
                return false;
            }


            // Get a user-message related to the cumulative score.
            if (projectItem!.Mentions == null)
                projectItem.Mentions = new();

            var mention = _mentions.GetMention(projectItem.SuccessRate,
                projectItem.Mentions.HistoryEntities, projectItem.Mentions.HistoryTextIds);

            if ((mention.Persons?.Length ?? 0) > 0)
                projectItem.Mentions.HistoryEntities.AddRange(mention.Persons!);

            if ((mention.Enterprises?.Length ?? 0) > 0)
                projectItem.Mentions.HistoryEntities.AddRange(mention.Enterprises!);

            projectItem.Mentions.HistoryTextIds.Add(mention.ID);

            if (!CanSaveProject(projectItem, out error))
                return false;


            // Build the list of recommended chapters for review.
            List<ChapterReviewBookItem> reviewChapters;
            List<ChapterMasteryItem> masteryChapters;
            (reviewChapters, masteryChapters) = ReviewingHelper.GenerateRecommendations(projectItem);


            // Returns the recommendations
            plan = new()
            {
                Mention = mention.Text,
                ReviewChapters = reviewChapters,
                MasteryChapters = masteryChapters
            };

            return true;
        }


        /// <summary>
        /// Load all books referenced by the exams included in the project.
        /// </summary>
        private bool CanLoadBooks(RevisionProjectItem project, out List<RevisionBookHolder> books, out ValidationMessage? error)
        {
            object locker = new();
            bool hasFailed = false;
            ValidationMessage? lerror = null;
            List<RevisionBookHolder> lbooks = [];

            Parallel.ForEach(project.Exams, exam =>
            {
                try
                {
                    LogTracer tracer = new();

                    string uri = $"{exam.Bid}.{ObjectExtensions.InitialMarkdown}";
                    string json = _catalogStorage.ReadJson(tracer, uri);

                    Book book = JsonTool.To<Book>(json)!;

                    if (book == null)
                    {
                        lerror = new ValidationMessage(RevisionProjectCodes.CanLoadBooksFailed,
                            string.Format(RevisionProjectMessages.CanLoadBooksFailed, exam.Bid));
                        hasFailed = true;
                        return;
                    }

                    lock (locker)
                        lbooks.Add(new RevisionBookHolder(book));
                }
                catch (Exception ex)
                {
                    lock (locker)
                    {
                        lerror = new ValidationMessage(RevisionProjectCodes.CanLoadBooksException,
                            string.Format(RevisionProjectMessages.CanLoadBooksException, exam.Bid));
                        hasFailed = true;
                    }

                    Console.Error.WriteLine($"BID:{exam.Bid}, {RevisionProjectCodes.CanLoadBooksException} - {ex.Message}");
                    return;
                }
            });

            books = lbooks;
            error = lerror;
            return !hasFailed;
        }


        /// <summary>
        /// Save the answered questions and return a new block of questions to the user.
        /// </summary>
        public bool CanProcessAnswerCycle(Guid projectId, Guid sessionId, RevisionProjectAnswersBlock answers,
            out RevisionProjectQuestionsBlock? questionBlock, out ValidationMessage? error)
        {
            if (!(answers.NoAnsweredIndex?.Count > 0))
                throw new ArgumentException("Internal error: missing no answered list");

            questionBlock = null;


            // Load the revision project
            if (!CanLoadData(projectId, out RevisionProjectItem? projectItem,
                    out RevisionProjectProfileItem? profileProjectItem, out error) ||
                !CanGetActiveSession(sessionId, projectItem!, out RevisionSession? session, out error))
                return false;


            questionBlock = GRAD.NextBlock(answers.NoAnsweredIndex ?? [],
                session!, projectItem!, _revisionSettings.BlockSize);

            if (GRAD.IsCompleted(session!))
            {
                if (!UpdateEndOfSession(session!, projectItem!, profileProjectItem!, out error))
                    return false;
            }
            else
            {
                if (!CanSaveProject(projectItem!, out error))
                    return false;
            }

            Debug.WriteLine(">>>> CanProcessAnswerCycle");
            return true;
        }


        /// <summary>
        /// Save the answered questions.
        /// </summary>
        public bool CanProcessAnswerCycle(Guid projectId, Guid sessionId,
            RevisionProjectAnswersBlock answers, out ValidationMessage? error)
        {
            if (!(answers.Answers?.Count > 0))
                throw new ArgumentException("Internal error: missing answers list");


            // Load the revision project
            if (!CanLoadData(projectId, out RevisionProjectItem? projectItem,
                    out RevisionProjectProfileItem? profileProjectItem, out error) ||
                !CanGetActiveSession(sessionId, projectItem!, out RevisionSession? session, out error))
                return false;


            answers.Answers.ForEach(ans =>
            {
                _ = ans.Index ?? throw new Exception("Missing value for the question index");
                _ = ans.ScoreLevel ?? throw new Exception("Missing value for the score level");

                var kpi = session!.UnifiedQuestionSet!.FirstOrDefault(q => q.PresentedIndex == ans.Index!.Value);
                _ = kpi ?? throw new Exception($"The presented question's index could not be found (index={ans.Index})");

                kpi.Answered = true;
                kpi.ScoreLevel = ans.ScoreLevel.Value;

                AddHistory(projectItem!, kpi, ans.ScoreLevel.Value);
            });


            if (GRAD.IsCompleted(session!))
            {
                if (!UpdateEndOfSession(session!, projectItem!, profileProjectItem!, out error))
                    return false;
            }
            else
            {
                if (!CanSaveProject(projectItem!, out error))
                    return false;
            }

            Debug.WriteLine(">>>> CanProcessAnswerCycle");
            return true;
        }


        /// <summary>
        /// Load the exams offset definitions from the storage.
        /// </summary>
        private bool CanLoadExams(List<Guid> eids, out List<RevisionProjectItemExam> definitions,
            out List<ExamScores> scores, out ValidationMessage? error)
        {
            LogTracer tracer = new();
            definitions = [];
            scores = [];

            foreach (var eid in eids)
            {
                var json = _catalogStorage.ReadJson(tracer, $"{eid.ToString().ToLower()}.{ObjectExtensions.ExamJson}");

                if (tracer.HasError)
                {
                    var logerr = tracer.Logs.First(l => l.Severity == Severity.Error);
                    error = new ValidationMessage(logerr.Code, logerr.Text!);
                    return false;
                }

                if (!SerializationHelper.Deserialize(json, out Exam? exam, out error))
                    return false;

                definitions.Add(new RevisionProjectItemExam()
                {
                    Eid = exam!.Eid,
                    Bid = exam.Bid,
                    Date = exam.Date.GetValueOrDefault(),
                    Title = exam.Title,
                    Version = exam.Version,
                    Questions = exam.Questions
                });

                // The BID value is utilized to generate a URL that includes the
                // ChapterNo, guiding the user to the corresponding section in the book.
                definitions.ForEach(def => def.Questions.ForEach(q => q.Bid = exam.Bid));

                scores.Add(exam.Scores!);
            }

            error = null;
            return true;
        }


        /// <summary>
        /// Format the user's revision-project profile ID.
        ///
        /// The username is a display/audit value only. Storage must use the
        /// immutable tenant/object identity so two users with the same username
        /// in different tenants cannot address the same blob.
        /// </summary>
        public string ToUserProfile()
        {
            ProfileIdentity identity = new(_userProfile.TenantId, _userProfile.ObjectId);
            return $"{identity.StorageKey}/profile.json";
        }


        /// <summary>
        /// Format the ID for the storage content reference of the specified user.
        /// </summary>
        public string ToUserProjectId(Guid projectId)
        {
            ProfileIdentity identity = new(_userProfile.TenantId, _userProfile.ObjectId);
            return $"{identity.StorageKey}/{projectId}.json";
        }


        /// <summary>
        /// Save or update a project revision in the storage.
        /// </summary>
        private bool CanSaveProject(RevisionProjectItem project, out ValidationMessage? error)
        {
            LogTracer tracer = new();

            if (!SerializationHelper.Serialize(project, out string? json, out error))
                return false;

            _projectStorage.WriteJson(tracer, ToUserProjectId(project.Id), json!, overwrite: true);

            if (tracer.HasError)
            {
                var logerr = tracer.Logs.First(l => l.Severity == Severity.Error);
                error = new ValidationMessage(logerr.Code, logerr.Text!);
                return false;
            }

            return true;
        }


        /// <summary>
        /// Load a project revision from the storage.
        /// If the profile does not exist, it will be created in memory.
        /// </summary>
        private RevisionProjectUserProfile ReadOrCreateRevisionProfile()
        {
            LogTracer tracer = new();
            string json = _projectStorage.ReadJson(tracer, ToUserProfile());

            if (json == null)
                // Create if not found
                return new RevisionProjectUserProfile()
                {
                    UserId = _userProfile.UserId,
                    IsEnabled = _userProfile.IsEnabled
                };

            if (!SerializationHelper.Deserialize(json,
                out RevisionProjectUserProfile? profile, out ValidationMessage? error))

                throw new Exception(error!.Message);

            return profile;
        }


        /// <summary>
        /// Save the user's revised profile to storage.
        /// </summary>
        private bool CanSaveRevisionProfile(out ValidationMessage? error)
        {
            LogTracer tracer = new();

            if (!SerializationHelper.Serialize(_projectProfile, out string? json, out error))
                return false;

            string storageId = ToUserProfile();
            ETagJsonStorage? current = _projectStorage.ReadJsonWithETag(tracer, storageId);

            ETagStorageReference? saved = current?.ETag is { Length: > 0 } etag
                ? _projectStorage.WriteJsonIfMatch(tracer, storageId, json!, etag)
                : _projectStorage.WriteJson(tracer, storageId, json!, overwrite: false) as ETagStorageReference;

            if (saved is null || tracer.HasError)
            {
                var logerr = tracer.Logs.First(l => l.Severity == Severity.Error);
                error = new ValidationMessage(logerr.Code, logerr.Text!);
                return false;
            }

            return true;
        }


        /// <summary>
        /// Load a project revision from the storage.
        /// </summary>
        private bool CanLoadProject(Guid projectId, out RevisionProjectItem? project, out ValidationMessage? error)
        {
            LogTracer tracer = new();
            string json = _projectStorage.ReadJson(tracer, ToUserProjectId(projectId));
            return SerializationHelper.Deserialize(json, out project, out error);
        }


        /// <summary>
        /// Delete the project revision from the storage.
        /// </summary>
        private bool CanDeleteProject(Guid projectId, out ValidationMessage? error)
        {
            LogTracer tracer = new();

            _projectStorage.Delete(tracer, ToUserProjectId(projectId));

            if (tracer.HasError)
            {
                var logerr = tracer.Logs.First(l => l.Severity == Severity.Error);
                error = new ValidationMessage(logerr.Code, logerr.Text!);
                return false;
            }

            error = null;
            return true;
        }


        /// <summary>
        /// Try to load the revision-project with a session enabled from the storage.
        /// </summary>
        private bool CanLoadSessionEnabledData(Guid projectId, out RevisionProjectItem? projectItem,
            out RevisionProjectProfileItem? profileProjectItem, out ValidationMessage? error)
        {
            if (!CanLoadData(projectId, out projectItem, out profileProjectItem, out error))
                return false;

            if (!profileProjectItem!.SessionEnabled || projectItem!.Sessions?.Last().IsActive != true)
            {
                error = new(RevisionProjectCodes.ProjectWithoutActiveSession1,
                    RevisionProjectMessages.ProjectWithoutActiveSession);
                return false;
            }

            return true;
        }


        /// <summary>
        /// Try to load the revision-project from the storage.
        /// </summary>
        private bool CanLoadData(Guid projectId, out RevisionProjectItem? projectItem,
            out RevisionProjectProfileItem? profileProjectItem, out ValidationMessage? error)
        {
            projectItem = null;
            profileProjectItem = null;

            // Load the revision project
            if (!CanLoadProject(projectId, out projectItem, out error))
                return false;

            // Load from the profile
            profileProjectItem = _projectProfile.RevisionProjects.FirstOrDefault(rp => rp.Id == projectId);
            if (profileProjectItem == null)
            {
                error = new(RevisionProjectCodes.ProjectIdNotBoundOrNotExist2,
                    RevisionProjectMessages.ProjectIdNotBoundOrNotExist);
                return false;
            }

            return true;
        }


        /// <summary>
        /// Try to load the active session from the revision-project.
        /// </summary>
        private static bool CanGetActiveSession(Guid sessionId, RevisionProjectItem projectItem,
            out RevisionSession? session, out ValidationMessage? error)
        {
            session = projectItem!.Sessions.LastOrDefault();

            if (session?.Id != sessionId)
            {
                error = new ValidationMessage(RevisionProjectCodes.SessionIdNotMatch1,
                    RevisionProjectMessages.SessionIdNotMatch);
                return false;
            }

            error = null;
            return true;
        }


        /// <summary>
        /// Mark the session as inactive for both the session and the profile.
        /// </summary>
        private bool UpdateEndOfSession(RevisionSession session, RevisionProjectItem project,
            RevisionProjectProfileItem profile, out ValidationMessage? error)
        {
            session.IsActive = false;
            session.EndedDate = DateTime.Now;
            profile.SessionEnabled = false;

            int max = 0;
            int total = 0;
            foreach (var item in session.UnifiedQuestionSet!)
            {
                var scores = project.AnswerWeights[item.ExamIndex];
                var question = project.Exams[item.ExamIndex].Questions[item.QuestionIndex];

                int score = GetScore(scores, question.KindEnum);
                max += score;

                if (item.Answered)
                    if (item.IsCorrect)
                        total += score;
                    else if (item.IsPartialyCorrect)
                        total += 1;
            }

            session.SuccessRate = total * 100 / max;
            project.SuccessRate = GRAD.CaculRate(project);

            if (!CanSaveRevisionProfile(out error))
                return false;

            // Save the project only if the revision has been saved  
            if (!CanSaveProject(project!, out error))
                return false;

            Debug.WriteLine(">>>> UpdateEndOfSession");
            return true;
        }


        private static void AddHistory(RevisionProjectItem project, QuestionForeignKey key, int scoreLevel)
        {
            var kpi = project.QuestionsKpi.FirstOrDefault(
                item => item.ExamIndex.Equals(key.ExamIndex) && item.QuestionIndex.Equals(key.QuestionIndex));

            _ = kpi ?? throw new Exception($"Internal error: KPI not found for the specified question reference");

            RevisionQuestionKpiHistory history = new()
            {
                Date = DateTime.Now,
                ScoreLevel = scoreLevel
            };

            GRAD.ApplyDistribution(kpi, history, scoreLevel);
            kpi.History.Add(history);
        }

        private static int GetScore(ExamScores scores, ExamQuestionTypes type) => type switch
        {
            ExamQuestionTypes.Text => scores.Text,
            ExamQuestionTypes.Choices => scores.Choices,
            ExamQuestionTypes.YesNo => scores.YesNo,
            ExamQuestionTypes.Select => scores.Select,
            ExamQuestionTypes.WordBox => scores.WordBox,
            ExamQuestionTypes.FindError => scores.FindError,
            ExamQuestionTypes.LineLink => scores.LineLink,
            ExamQuestionTypes.MatrixCategory => scores.MatrixCategory,
            ExamQuestionTypes.Flow => scores.Flow,
            ExamQuestionTypes.Scrambled => scores.Scrambled,
            ExamQuestionTypes.Intruder => scores.Intruder,
            _ => throw new Exception($"Unsupported question type {typeof(ExamQuestionTypes).Name}.{type}"),
        };
    }
}
