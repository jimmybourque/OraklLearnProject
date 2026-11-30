using JbtiEvolution.OraklLearn.Core;
using JbtiEvolution.OraklLearn.Generator.Books;
using JbtiEvolution.OraklLearn.Types;
using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using System.Text.Json;

namespace JbtiEvolution.OraklLearn.Generator.Financial
{
    public abstract class CreditClaimBase : IPricingCalculable
    {
        private readonly IStorage _profileStorage;
        protected ITracable Tracer { get; private set; }
        protected CostingProfile CostingProfile { get; private set; }
        protected int? PreauthorizedCost { get; private set; }
        protected Guid? JobId { get; private set; }
        protected string Username { get; private set; }

        public virtual void Reset()
        {
            PreauthorizedCost = null;
        }

        public CreditClaimBase(ITracable tracer, IStorage profileStorage, string username)
        {
            ArgumentNullException.ThrowIfNull(tracer);
            ArgumentNullException.ThrowIfNull(profileStorage);

            if (string.IsNullOrEmpty(username))
                throw new ArgumentNullException(nameof(username));

            Tracer = tracer;
            _profileStorage = profileStorage;
            Username = username;
        }

        public abstract bool IsValidInvoice(out int? total);

        public bool CanPreauthorized(Guid jobId)
        {
            // Load the same pricing profile that was returned to the browser: a per-user
            // profile takes precedence over the system default.
            if (!CanLoadUserProfile(out UserProfile? userProfile, out string? _) ||
                !CanLoadCosting(userProfile!))
                return false;

            // Check if the total recorded in the transaction matches the recalculated total.
            if (!IsValidInvoice(out int? total))
            {
                Tracer.TraceEvent(Severity.Error,
                    SystemCodes.CreditClaimCalculationErrorDetection,
                    SystemCodesMessages.CreditClaimCalculationErrorDetection);

                // When there is tampering, the account is locked immediately
                LockUser(Username,
                    SystemCodesMessages.CreditClaimCalculationErrorDetection,
                    jobId, _profileStorage, Tracer);

                return false;
            }


            // Check if there are enough credits to generate the book.
            if (userProfile!.Finance.Credits < total)
            {
                Tracer.TraceEvent(Severity.Error, SystemCodes.CreditClaimInsufficientCredit,
                    string.Format(SystemCodesMessages.CreditClaimInsufficientCredit, total, userProfile?.Finance?.Credits));
                return false;
            }


            Tracer.TraceEvent(Severity.Information,
                SystemCodes.CreditClaimPreauthorizationSucceeded,
                string.Format(SystemCodesMessages.CreditClaimPreauthorizationSucceeded, total));

            JobId = jobId;
            PreauthorizedCost = total;
            return true;
        }

        /// <summary>
        /// Update the user profile. Add the reference to the generated book in the profile.
        /// </summary>
        public bool CanClaim(Guid jobId, Type jobType, UserContent? entry = null)
        {
            try
            {
                if (!CanLoadUserProfile(out UserProfile? userProfile, out string? eTag))
                    return false;

                userProfile!.Finance.Credits -= PreauthorizedCost.GetValueOrDefault();

                // Either the entry reference is provided for a book or an exam, or the
                // instance type is provided to generate a message for the event.
                if (entry != null)
                    AddEventAndContent(jobId, entry, userProfile);
                else
                    AddEvent(jobId, jobType, userProfile);

                return UpdateUserProfile(Username, userProfile, _profileStorage, Tracer, eTag);
            }
            catch (Exception ex)
            {
                Tracer.TraceEvent(Severity.Error, SystemCodes.CreditClaimUpdateProfileException,
                    SystemCodesMessages.CreditClaimUpdateProfileException);

                Tracer.TraceEvent(Severity.Error, SystemCodes.CreditClaimUpdateProfileException,
                    ex.Message);

                return false;
            }
        }

        /// <summary>
        /// Add an event when the job is not a generated-book or generated-exam.
        /// </summary>
        private void AddEvent(Guid jobId, Type jobType, UserProfile userProfile)
        {
            if (jobType == typeof(BookStructureBuilder))
            {
                userProfile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.Now,
                    ConfirmedDate = DateTime.Now,
                    TraceId = jobId,
                    TransactionId = jobId,
                    Message = Resources.BookStructure,
                    Cost = PreauthorizedCost.GetValueOrDefault()
                });
            }
            else if (jobType == typeof(TopicFinetuner))
            {
                userProfile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.Now,
                    ConfirmedDate = DateTime.Now,
                    TraceId = jobId,
                    TransactionId = jobId,
                    Message = Resources.TopicFinetuner,
                    Cost = PreauthorizedCost.GetValueOrDefault()
                });
            }
        }

        /// <summary>
        /// Add an event for the generated book or exam.
        /// Add the content to the profile's collection.
        /// </summary>
        private void AddEventAndContent(Guid jobId, UserContent entry, UserProfile userProfile)
        {
            // For safety: check if the book is already in the user's collection
            if (!userProfile.Collection.Any(b => b.Bid == entry!.Bid))
            {
                string message = entry.Kind == ContentKinds.Book
                    ? string.Format(SystemCodesMessages.EventGeneratedBook, entry.Title, entry.Bid)
                    : string.Format(SystemCodesMessages.EventGeneratedExam, entry.Title, entry.Bid);

                userProfile.Events.Add(new UserProfileEvent()
                {
                    Date = DateTime.Now,
                    ConfirmedDate = DateTime.Now,
                    TraceId = jobId,
                    TransactionId = jobId,
                    Message = message,
                    Cost = PreauthorizedCost.GetValueOrDefault()
                });

                userProfile.Collection.Add(entry);
            }
        }

        private bool CanLoadUserProfile(out UserProfile? profile, out string? eTag)
        {
            // Load the user's profile
            profile = LoadUserProfile(Username, _profileStorage, Tracer, out eTag);

            if (profile == null)
            {
                Tracer.TraceEvent(Severity.Error, SystemCodes.CreditClaimUserProfileNotFound,
                    string.Format(SystemCodesMessages.CreditClaimUserProfileNotFound, Username));
                return false;
            }

            return true;
        }

        private bool CanLoadDefaultCosting()
        {
            try
            {
                string? costJson = _profileStorage.ReadJson(Tracer, $"{ObjectExtensions.ProfileStorage_SystemPrefix}/{ObjectExtensions.ProfileStorage_DefaultCostFile}");

                if (costJson == null)
                    return false;

                CostingProfile = JsonTool.To<CostingProfile>(costJson)!;
                return true;
            }
            catch (Exception ex)
            {
                Tracer.TraceEvent(Severity.Error, SystemCodes.CreditClaimLoadProfileException, ex.Message);
                return false;
            }
        }

        private bool CanLoadCosting(UserProfile profile)
        {
            if (profile.Finance.Costing?.HasValidValues() == true)
            {
                CostingProfile = profile.Finance.Costing;
                return true;
            }

            return CanLoadDefaultCosting();
        }

        private static bool LockUser(string username, string reason, Guid? transactionId,
            IStorage storage, ITracable tracer)
        {
            UserProfile? profile = LoadUserProfile(username, storage, tracer, out string? eTag);

            profile.IsEnabled = false;
            profile.Events.Add(new UserProfileEvent()
            {
                Date = DateTime.Now,
                Message = $"User locked: {reason}",
                TransactionId = transactionId
            });

            if (!UpdateUserProfile(username, profile, storage, tracer, eTag))
            {
                tracer.TraceEvent(Severity.Error, SystemCodes.LockingUserFailed,
                    SystemCodesMessages.LockingUserFailed);
                return false;
            }

            return true;
        }

        private static bool UpdateUserProfile(string profileKey, UserProfile profile, IStorage storage, ITracable tracer, string eTag)
        {
            string profileUri = GetProfileStorageId(profileKey);

            JsonSerializerOptions options = new() { WriteIndented = true };

            string json = JsonTool.From(profile);
            var reference = storage.WriteJsonIfMatch(tracer, profileUri, json, eTag);

            return reference != null;
        }

        private static UserProfile LoadUserProfile(string username, IStorage storage, ITracable tracer, out string? eTag)
        {
            string profileUri = GetProfileStorageId(username);
            eTag = null;

            ETagJsonStorage? data = storage.ReadJsonWithETag(new LogTracer(), profileUri);

            if (data == null)
            {
                tracer.TraceEvent(Severity.Error, SystemCodes.UserProfileNotExists,
                    SystemCodesMessages.UserProfileNotExists);
                return null;
            }

            var profile = JsonTool.To<UserProfile>(data.Json);

            if (profile!.Finance == null)
                profile.Finance = new FinancialProfile();

            eTag = data.ETag;
            return profile;
        }

        private static string GetProfileStorageId(string profileKey)
        {
            if (!ProfileIdentity.TryParseStorageKey(profileKey, out ProfileIdentity identity))
                throw new ArgumentException("Profile identity must be a valid tenantId-objectId key.", nameof(profileKey));

            return identity.StorageId;
        }
    }
}
