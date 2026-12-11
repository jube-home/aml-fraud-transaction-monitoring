/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.ComponentModel;
using System.Text;
using FluentValidation.Results;
using Jube.AskJooby.Security;
using Jube.AskJooby.Settings;
using Jube.AskJooby.Settings.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.AskJoobyConversation;
using Jube.Resources;
using Jube.Service.Agent.Models;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.AskJoobyConversation.Pdf;
using Jube.Service.AskJoobyConversation.Pdf.Exceptions;
using Jube.Service.AskJoobyConversation.Pdf.Interfaces;
using Jube.Service.AskJoobyConversation.Pdf.Models;
using Jube.Service.Exceptions.AskJoobyConversation;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.CaseFile;
using Jube.Service.Security;
using Jube.UploadScan;
using Jube.UploadScan.Exceptions;
using Jube.UploadScan.Interfaces;
using Jube.UploadScan.Models;
using Jube.Validations.AskJoobyConversation;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.AskJoobyConversation
{
    public sealed class AskJoobyFileService
    {
        public const string ImageSettingKey = "AskJoobyAllowImageAttachments";
        public static readonly string[] TextExtensions = [".txt", ".md", ".csv", ".json", ".log"];
        private static readonly int[] permissions = [AskJoobyPermissions.Access];
        private readonly ILog auditLog;
        private readonly AskJoobyConversationRepository conversationRepository;
        private readonly DbContext dbContext;
        private readonly IAskJoobyPdfExtractor pdfExtractor;
        private readonly IUploadScanGate uploadScanGate;
        private readonly IAskJoobySettings? settings;
        private readonly AskJoobyFileRepository fileRepository;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private AskJoobyFileService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, IAskJoobySettings? settings, IUploadScanGate uploadScanGate,
            IAskJoobyPdfExtractor pdfExtractor)
        {
            this.dbContext = dbContext;
            this.settings = settings;
            this.uploadScanGate = uploadScanGate;
            this.pdfExtractor = pdfExtractor;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            conversationRepository = new AskJoobyConversationRepository(dbContext, tenantRegistryId, userName, true);
            fileRepository = new AskJoobyFileRepository(dbContext, tenantRegistryId, userName, true);
        }

        private static AskJoobyFileDto ToDto(AskJoobyFile file)
        {
            return new AskJoobyFileDto
            {
                Id = file.Id,
                AskJoobyConversationId = file.AskJoobyConversationId ?? 0,
                Name = file.Name,
                ContentType = file.ContentType,
                Size = file.Size,
                CreatedUser = file.CreatedUser,
                CreatedDate = file.CreatedDate.HasValue
                    ? new DateTimeOffset(DateTime.SpecifyKind(file.CreatedDate.Value, DateTimeKind.Utc))
                    : null
            };
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[AskJoobyConversationResources.PermissionDenied], permissions);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<AskJoobyFileService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token: token);
        }

        public static Task<AskJoobyFileService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            IAskJoobySettings? settings, IUploadScanGate? uploadScanGate, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), settings, uploadScanGate, token: token);
        }

        internal static async Task<AskJoobyFileService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            IAskJoobySettings? settings = null, IUploadScanGate? uploadScanGate = null,
            IAskJoobyPdfExtractor? pdfExtractor = null, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyConversationResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyFile.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyFile.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyFileService(dbContext, userName, resolvedTenantRegistryId.Value, permissionValidation,
                log, auditLog, serviceChangeBus, strings, settings, uploadScanGate ?? UploadScanGateProvider.Current,
                pdfExtractor ?? AskJoobyPdfExtractionGate.Shared);
        }

        [Description("Lists the files attached to one AskJooby conversation.")]
        [ServiceOperation("AskJoobyFileList", OperationKind.Read, Idempotent = true)]
        public async Task<List<AskJoobyFileDto>> ListAsync(
            [Description("The conversation's Id.")]
            int conversationId, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyFile", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyFile.List");

                var files = await fileRepository.ListByConversationAsync(conversationId, token).ConfigureAwait(false);
                var dtos = files.Select(ToDto).ToList();
                op.Entity(conversationId);
                op.Rows(dtos.Count);

                return dtos;
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyFile.List: unexpected failure id={conversationId} user={userName}", ex);
                throw;
            }
        }

        [Description("Uploads a file, attaching it to an AskJooby conversation. Three kinds are accepted, decided " +
                     "from the content as well as the name: text (.txt, .md, .csv, .json, .log, at most 10MB), PDF " +
                     "(.pdf, at most 10MB and 50 pages, not password protected, read into markdown with its images) " +
                     "and image (.png, .jpg, .jpeg, .gif, .webp, at most 5MB and 40 million pixels, only while image " +
                     "attachments are switched on). A conversation holds at most 50MB. A file may be refused by the malware " +
                     "scan. Not idempotent.")]
        [ServiceOperation("AskJoobyFileUpload", OperationKind.Write, Idempotent = false)]
        public async Task<AskJoobyFileDto> UploadAsync(
            [Description("The conversation's Id.")]
            int conversationId,
            [Description("The file's name, claimed type and raw bytes.")]
            AskJoobyFileUploadRequestDto request,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyFile", "Upload", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyFile.Upload");

                var conversation = await conversationRepository.GetByIdAsync(conversationId, token)
                    .ConfigureAwait(false);

                if (conversation is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.NotFound]);
                }

                var safe = new AskJoobyFileUploadRequestDto
                {
                    FileName = CaseFileName.Clean(request.FileName),
                    ContentType = request.ContentType,
                    Content = request.Content
                };

                var validation = await new AskJoobyFileUploadValidator(strings).ValidateAsync(safe, token)
                    .ConfigureAwait(false);

                if (!validation.IsValid)
                {
                    throw new DtoValidationException(validation);
                }

                var name = safe.FileName!;
                var content = safe.Content!;
                var type = CheckContent(name, content);
                var held = await fileRepository.SumSizeByConversationAsync(conversationId, token)
                    .ConfigureAwait(false);

                EnsureWithinBudget(held + content.LongLength);

                var imagesAllowed = await ImagesAllowedAsync(token).ConfigureAwait(false);

                if (type.Kind == AskJoobyContentKind.Image && !imagesAllowed)
                {
                    throw Refused("ImagesSwitchedOff", strings[AskJoobyConversationResources.ImagesSwitchedOff]);
                }

                await ScanAsync(name, content, token).ConfigureAwait(false);

                var children = type.Kind == AskJoobyContentKind.Pdf
                    ? await ExtractAsync(conversationId, name, content, imagesAllowed, token).ConfigureAwait(false)
                    : [];

                EnsureWithinBudget(held + content.LongLength + children.Sum(child => child.Size ?? 0));

                var saved = await InsertAsync(new AskJoobyFile
                {
                    AskJoobyConversationId = conversationId,
                    Object = content,
                    Name = name,
                    ContentType = type.MediaType,
                    Extension = Path.GetExtension(name).ToLowerInvariant(),
                    Size = content.LongLength,
                    KindId = (short)AskJoobyFileKind.Upload
                }, children, token).ConfigureAwait(false);

                op.Entity(saved.Id);
                op.Created();

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJoobyFile.Upload: uploaded id={saved.Id} conversationId={conversationId} " +
                             $"kind={type.Kind} children={children.Count} user={userName}");
                }

                return ToDto(saved);
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);

                log.Error(
                    $"AskJoobyFile.Upload: unexpected failure conversationId={conversationId} user={userName}", ex);

                throw;
            }
        }

        private AskJoobyContentType CheckContent(string name, byte[] content)
        {
            var claimed = AskJoobyAttachmentTypePolicy.ForExtension(name)
                          ?? throw Refused("FileContentMismatch",
                              strings[AskJoobyConversationResources.FileContentMismatch]);

            var limit = claimed.Kind switch
            {
                AskJoobyContentKind.Pdf => AskJoobyAttachmentLimits.PdfBytes,
                AskJoobyContentKind.Image => AskJoobyAttachmentLimits.ImageBytes,
                _ => AskJoobyAttachmentLimits.TextFileBytes
            };

            if (content.LongLength > limit)
            {
                throw Refused("FileTooLarge",
                    strings[AskJoobyConversationResources.FileTooLarge, limit / (1024 * 1024)]);
            }

            var type = AskJoobyAttachmentTypePolicy.Decide(name, content)
                       ?? throw Refused("FileContentMismatch",
                           strings[AskJoobyConversationResources.FileContentMismatch]);

            if (type.Kind != AskJoobyContentKind.Image)
            {
                return type;
            }

            if (!AskJoobyImageHeader.TryRead(content, out var width, out var height))
            {
                throw Refused("ImageUnreadable", strings[AskJoobyConversationResources.ImageUnreadable]);
            }

            return (long)width * height > AskJoobyAttachmentLimits.ImagePixels
                ? throw Refused("ImageTooLarge", strings[AskJoobyConversationResources.ImageTooLarge,
                    AskJoobyAttachmentLimits.ImagePixels / 1_000_000])
                : type;
        }

        private void EnsureWithinBudget(long bytes)
        {
            if (bytes > AskJoobyAttachmentLimits.ConversationBytes)
            {
                throw Refused("ConversationFileBudgetReached",
                    strings[AskJoobyConversationResources.ConversationFileBudgetReached,
                        AskJoobyAttachmentLimits.ConversationBytes / (1024 * 1024)]);
            }
        }

        private async Task<bool> ImagesAllowedAsync(CancellationToken token)
        {
            var snapshot = settings is null
                ? AskJoobySettingsSnapshot.FromEnvironment(null)
                : await settings.SnapshotAsync(tenantRegistryId, token).ConfigureAwait(false);

            return snapshot.Flag(ImageSettingKey);
        }

        private async Task ScanAsync(string name, byte[] content, CancellationToken token)
        {
            try
            {
                await uploadScanGate.EnsureCleanAsync(
                    new UploadScanSubject(UploadScanSource.AskJoobyFile, tenantRegistryId, userName, name), content,
                    token).ConfigureAwait(false);
            }
            catch (UploadScanRefusedException ex)
                when (ex.Outcome is UploadScanOutcome.Infected or UploadScanOutcome.Blocked)
            {
                throw Refused("FileRejectedByScanner", strings[AskJoobyConversationResources.FileRejectedByScanner]);
            }
            catch (UploadScanRefusedException)
            {
                throw Refused("FileScanUnavailable", strings[AskJoobyConversationResources.FileScanUnavailable]);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Error($"AskJoobyFile.Upload: the malware scanner failed user={userName}", ex);

                throw Refused("FileScanUnavailable", strings[AskJoobyConversationResources.FileScanUnavailable]);
            }
        }

        private async Task<List<AskJoobyFile>> ExtractAsync(int conversationId, string name, byte[] content,
            bool includeImages, CancellationToken token)
        {
            AskJoobyPdfExtraction extraction;

            try
            {
                extraction = await pdfExtractor.ExtractAsync(content, includeImages, token).ConfigureAwait(false);
            }
            catch (AskJoobyPdfRefusedException ex)
            {
                throw Refused($"Pdf{ex.Reason}", PdfRefusal(ex.Reason));
            }

            var markdown = Encoding.UTF8.GetBytes(extraction.Markdown);

            List<AskJoobyFile> children =
            [
                Child(conversationId, AskJoobyAttachmentNames.Child(name, string.Empty, ".md"), "text/markdown",
                    markdown, AskJoobyFileKind.ExtractedText),
                .. extraction.Images.Select(image => Child(conversationId,
                    AskJoobyAttachmentNames.Child(name, "." + image.Label,
                        image.MediaType == "image/jpeg" ? ".jpg" : ".png"),
                    image.MediaType, image.Bytes, AskJoobyFileKind.ExtractedImage))
            ];

            return children;
        }

        private static AskJoobyFile Child(int conversationId, string name, string mediaType, byte[] content,
            AskJoobyFileKind kind)
        {
            return new AskJoobyFile
            {
                AskJoobyConversationId = conversationId,
                Object = content,
                Name = name,
                ContentType = mediaType,
                Extension = Path.GetExtension(name).ToLowerInvariant(),
                Size = content.LongLength,
                KindId = (short)kind
            };
        }

        private string PdfRefusal(AskJoobyPdfRefusal reason)
        {
            return reason switch
            {
                AskJoobyPdfRefusal.Encrypted => strings[AskJoobyConversationResources.PdfEncrypted],
                AskJoobyPdfRefusal.TooManyPages => strings[AskJoobyConversationResources.PdfTooManyPages,
                    AskJoobyAttachmentLimits.PdfPages],
                AskJoobyPdfRefusal.Empty => strings[AskJoobyConversationResources.PdfEmpty],
                AskJoobyPdfRefusal.TimedOut => strings[AskJoobyConversationResources.PdfTimedOut],
                AskJoobyPdfRefusal.Busy => strings[AskJoobyConversationResources.PdfBusy],
                _ => strings[AskJoobyConversationResources.PdfUnreadable]
            };
        }

        private async Task<AskJoobyFile> InsertAsync(AskJoobyFile parent, List<AskJoobyFile> children,
            CancellationToken token)
        {
            if (children.Count == 0)
            {
                return await fileRepository.InsertAsync(parent, token).ConfigureAwait(false);
            }

            await using var transaction = await dbContext.BeginTransactionAsync(token).ConfigureAwait(false);

            var saved = await fileRepository.InsertAsync(parent, token).ConfigureAwait(false);

            foreach (var child in children)
            {
                child.ParentAskJoobyFileId = saved.Id;
                await fileRepository.InsertAsync(child, token).ConfigureAwait(false);
            }

            await transaction.CommitAsync(token).ConfigureAwait(false);

            return saved;
        }

        private DtoValidationException Refused(string code, string message)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"AskJoobyFile.Upload: refused ({code}) user={userName}");
            }

            return new DtoValidationException(new ValidationResult(
                [new ValidationFailure(nameof(AskJoobyFileUploadRequestDto.Content), message) { ErrorCode = code }]));
        }

        [Description("Downloads one previously-uploaded file's raw bytes.")]
        [ServiceOperation("AskJoobyFileDownload", OperationKind.Read, Idempotent = true)]
        public async Task<(byte[] Content, string ContentType, string Name)> DownloadAsync(
            [Description("The file's Id.")] int fileId, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyFile", "Download", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyFile.Download");

                var file = await fileRepository.GetByIdAsync(fileId, token).ConfigureAwait(false);

                if (file is null)
                {
                    throw new NotFoundException(strings[AskJoobyConversationResources.FileNotFound]);
                }

                op.Entity(fileId);

                var content = file.Object ?? [];

                return (content, CaseFileContentSniffer.Sniff(content), file.Name ?? "file");
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("notfound");
                throw;
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyFile.Download: unexpected failure id={fileId} user={userName}", ex);
                throw;
            }
        }

        [Description("Deletes one previously-uploaded file. Not idempotent.")]
        [ServiceOperation("AskJoobyFileDelete", OperationKind.Delete, Idempotent = false, Destructive = true)]
        public async Task DeleteAsync(
            [Description("The file's Id.")] int fileId, CancellationToken token = default)
        {
            using var op = OperationScope.Start("AskJoobyFile", "Delete", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("AskJoobyFile.Delete");

                await fileRepository.DeleteAsync(fileId, token).ConfigureAwait(false);

                op.Entity(fileId);
                op.Deleted();

                if (log.IsInfoEnabled)
                {
                    log.Info($"AskJoobyFile.Delete: deleted id={fileId} user={userName}");
                }
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (KeyNotFoundException)
            {
                op.Outcome("notfound");
                throw new NotFoundException(strings[AskJoobyConversationResources.FileNotFound]);
            }
            catch (OperationCanceledException)
            {
                op.Outcome("cancelled");
                throw;
            }
            catch (Exception ex)
            {
                op.Error(ex);
                log.Error($"AskJoobyFile.Delete: unexpected failure id={fileId} user={userName}", ex);
                throw;
            }
        }
    }
}