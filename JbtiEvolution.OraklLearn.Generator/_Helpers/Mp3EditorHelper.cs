using JbtiEvolution.OraklLearn.Types.Models;
using JbtiEvolution.OraklLearn.Types.Storing;
using JbtiEvolution.OraklLearn.Types.Tracing;
using NAudio.Wave;

namespace JbtiEvolution.OraklLearn.Generator
{
    internal static class Mp3EditorHelper
    {
        /// <summary>
        /// Merges audio pieces into a single MP3 file.
        /// </summary>
        public static bool CanMerge(List<StorageUri> audioUris, ITracable tracer, Guid jobId,
            IStorage workingStorage, IStorage publicStorage,
            string extension, string? taskId, out string? audioUri)
        {
            string? temporaryFile = null;
            try
            {
                temporaryFile = Path.Combine(Path.GetTempPath(), $"orakllearn-{Guid.NewGuid():N}.mp3");

                // A book can contain hundreds of megabytes of MP3 data. Keep the merged
                // file on disk instead of growing a MemoryStream on the managed heap.
                using (FileStream outputStream = new(temporaryFile, FileMode.CreateNew, FileAccess.ReadWrite,
                    FileShare.Read, bufferSize: 1024 * 1024, options: FileOptions.SequentialScan))
                {
                    foreach (var uri in audioUris)
                    {
                        IStorage storage = uri.Scopes == StorageScopes.Public ? publicStorage : workingStorage;

                        using (Stream blobStm = storage.ReadStream(tracer, uri.Uri, taskId))
                        {
                            if (blobStm == null)
                            {
                                tracer.TraceEvent(Severity.Error, SystemCodes.LegalNoticeMp3NotFound,
                                    string.Format(SystemCodesMessages.LegalNoticeMp3NotFound, uri.Uri));
                                audioUri = null;
                                return false;
                            }

                            using (Mp3FileReader mp3Reader = new(blobStm))
                            {
                                Mp3Frame mp3Frame;
                                while ((mp3Frame = mp3Reader.ReadNextFrame()) != null)
                                {
                                    // Write each MP3 frame to the output file.
                                    outputStream.Write(mp3Frame.RawData, 0, mp3Frame.RawData.Length);
                                }
                            }
                        }
                    }

                    outputStream.Position = 0;

                    var reference = publicStorage.WriteStream(tracer, jobId.ToString(), outputStream, extension, "audio/mpeg3");

                    audioUri = reference?.Id;
                    return true;
                }
            }
            catch (Exception ex)
            {
                tracer.TraceEvent(Severity.Error, SystemCodes.CanMergeException,
                    SystemCodesMessages.CanMergeException, taskId);

                tracer.TraceEvent(Severity.Error, SystemCodes.CanMergeException,
                    ex.Message, taskId);

                audioUri = null;
                return false;
            }
            finally
            {
                if (temporaryFile != null)
                {
                    try { File.Delete(temporaryFile); }
                    catch { /* Preserve the original merge result/error. */ }
                }
            }
        }
    }
}
