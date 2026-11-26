/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Microsoft.Extensions.Localization;
using Jube.Resources;
using FluentValidation.Results;
using System.Globalization;
using Jube.Data.Context;
using Jube.Data.Query.ListAskJoobyConversationsQuery;
using Jube.Data.Query.SearchAskJoobyConversationsQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Query.AskJoobyConversationSearch;
using Jube.Service.AskJoobyConversation;
using Jube.Service.Query.AskJoobyConversationSearch.Models;
using Jube.Service.Exceptions.Query.AskJoobyConversationSearch;
using Jube.Service.Security;
using log4net;
using Jube.Data.Query.SearchAskJoobyConversationsQuery.Models;
using Jube.Data.Helpers;

namespace Jube.Service.Query.AskJoobyConversationSearch
{
    public sealed class AskJoobyConversationSearchService
    {
        public const int ReadPermission = 91;
        public const int DefaultPageSize = 25;
        public const int MaximumPageSize = 100;
        public const int MaximumTextCharacters = 200;
        public const int MaximumUserCharacters = 255;
        public const string AutomatedUser = "AskJooby";

        private static readonly int[] readPermissions = [ReadPermission];

        private readonly ILog audit;
        private readonly ILog log;
        private readonly IStringLocalizer strings;
        private readonly DbContext dbContext;
        private readonly PermissionValidation permissionValidation;
        private readonly int tenantRegistryId;
        private readonly string userName;

        private AskJoobyConversationSearchService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog audit, IStringLocalizer strings)
        {
            this.log = log;
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.audit = audit;
        }

        public static IReadOnlyList<int> RequiredPermissions => readPermissions;

        public static async Task<AskJoobyConversationSearchService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, ILog? audit = null,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(AskJoobyConversationSearchResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("AskJoobyConversationSearch.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationSearchResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"AskJoobyConversationSearch.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[AskJoobyConversationSearchResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new AskJoobyConversationSearchService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, audit ?? LogManager.GetLogger("Jube.Audit"), strings);
        }

        public async Task<AskJoobyConversationSearchListDto> ListAsync(AskJoobyConversationSearchFilter? request,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversationSearch.List");

            request ??= new AskJoobyConversationSearchFilter();

            var pageSize = Math.Clamp(request.PageSize ?? DefaultPageSize, 1, MaximumPageSize);
            var filter = ParseFilter(request, Scope(request.TenantRegistryId));

            var result = new AskJoobyConversationSearchListDto { Landlord = permissionValidation.Landlord };

            if (filter is null)
            {
                return result;
            }

            filter.Take = pageSize + 1;

            var found = await new SearchAskJoobyConversationsQuery(dbContext).ExecuteAsync(filter, token)
                .ConfigureAwait(false);

            result.HasMore = found.Count > pageSize;
            result.Rows = [.. found.Take(pageSize).Select(Row)];
            result.NextAfterId = result.HasMore ? result.Rows[^1].Id : null;

            return result;
        }

        public async Task<AskJoobyConversationSearchDetailDto> GetAsync(int conversationId,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversationSearch.Get");

            var row = await RequireAsync(conversationId, token).ConfigureAwait(false);

            var entries = await new AskJoobyMessageRepository(dbContext)
                .ListEntriesByConversationAsync(conversationId, token).ConfigureAwait(false);

            AuditRead("Get", row);

            return new AskJoobyConversationSearchDetailDto
            {
                Summary = Row(row),
                Entries = AskJoobyConversationMapper.ToEntryDto(entries)
            };
        }

        public async Task<(string Markdown, string FileName)> GetTranscriptAsync(int conversationId,
            CancellationToken token = default)
        {
            EnsurePermitted("AskJoobyConversationSearch.Transcript");

            var row = await RequireAsync(conversationId, token).ConfigureAwait(false);
            var tenant = row.TenantRegistryId ?? tenantRegistryId;

            var conversation = await new AskJoobyConversationRepository(dbContext, tenant, row.CreatedUser)
                .GetByIdIncludingDeletedAsync(conversationId, token).ConfigureAwait(false)
                ?? throw new NotFoundException(strings[AskJoobyConversationSearchResources.ConversationNotFound]);

            var entries = await new AskJoobyMessageRepository(dbContext)
                .ListEntriesByConversationAsync(conversationId, token).ConfigureAwait(false);

            var files = await new AskJoobyFileRepository(dbContext, tenant, row.CreatedUser)
                .ListByConversationAsync(conversationId, token).ConfigureAwait(false);

            var compactions = await new AskJoobyCompactionRepository(dbContext, tenant, row.CreatedUser)
                .ListByConversationAsync(conversationId, token).ConfigureAwait(false);

            var generated = DateTime.UtcNow;

            AuditRead("Transcript", row);

            return (AskJoobyChatTranscriptMarkdownBuilder.Build(conversation, entries, files, compactions, generated,
                userName), AskJoobyChatTranscriptService.BuildFileName(conversation, generated));
        }

        private async Task<SearchAskJoobyConversationsQueryDto> RequireAsync(int conversationId,
            CancellationToken token)
        {
            var found = await new SearchAskJoobyConversationsQuery(dbContext).ExecuteAsync(
                new SearchAskJoobyConversationsQueryFilterDto
                {
                    TenantRegistryId = permissionValidation.Landlord ? null : tenantRegistryId,
                    ConversationId = conversationId,
                    State = AskJoobyConversationSearchState.Both,
                    Take = 1
                }, token).ConfigureAwait(false);

            return found.Count == 1 ? found[0] : throw new NotFoundException(strings[AskJoobyConversationSearchResources.ConversationNotFound]);
        }

        private static AskJoobyConversationSearchRowDto Row(SearchAskJoobyConversationsQueryDto row)
        {
            var origin = (AskJoobyConversationOrigin)(row.OriginId ?? (byte)AskJoobyConversationOrigin.User);
            var automated = Enum.IsDefined(origin) && origin != AskJoobyConversationOrigin.User;

            return new AskJoobyConversationSearchRowDto
            {
                Id = row.Id,
                Guid = row.Guid,
                TenantRegistryId = row.TenantRegistryId,
                TenantName = row.TenantName,
                Title = row.Title,
                CreatedUser = automated ? AutomatedUser : row.CreatedUser,
                RunAsUser = automated ? row.CreatedUser : null,
                Origin = Enum.IsDefined(origin) ? origin.ToString() : nameof(AskJoobyConversationOrigin.User),
                CreatedDate = row.CreatedDate,
                LastActivityDate = row.ActivityDate,
                Deleted = row.IsDeleted,
                DeletedDate = row.DeletedDate,
                DeletedUser = row.DeletedUser,
                Messages = row.Messages,
                Turns = row.Turns,
                Flagged = row.Flagged,
                GuardRejected = row.GuardRejected,
                Excerpt = row.Excerpt,
                CaseId = row.CaseId,
                ProcessInstanceId = row.ProcessInstanceId
            };
        }

        private SearchAskJoobyConversationsQueryFilterDto? ParseFilter(AskJoobyConversationSearchFilter request,
            int? scope)
        {
            var text = request.Text?.Trim() ?? string.Empty;

            if (text.Length > MaximumTextCharacters)
            {
                throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.Text),
                    AskJoobyConversationSearchResources.TextMaxLength, "TextMaximumLength",
                    MaximumTextCharacters.ToString(CultureInfo.InvariantCulture));
            }

            var user = request.User?.Trim() ?? string.Empty;

            if (user.Length > MaximumUserCharacters)
            {
                throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.User),
                    AskJoobyConversationSearchResources.UserMaxLength, "UserMaximumLength");
            }

            if (request.From is { } from && request.To is { } to && to < from)
            {
                throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.To),
                    AskJoobyConversationSearchResources.PeriodInvalid, "PeriodInvalid");
            }

            byte? origin = null;

            if (!string.IsNullOrWhiteSpace(request.Origin))
            {
                origin = Enum.TryParse<AskJoobyConversationOrigin>(request.Origin, true, out var parsed)
                         && Enum.IsDefined(parsed)
                    ? (byte)parsed
                    : throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.Origin),
                        AskJoobyConversationSearchResources.OriginInvalid, "OriginInvalid");
            }

            var state = AskJoobyConversationSearchState.Active;

            if (!string.IsNullOrWhiteSpace(request.State))
            {
                state = Enum.TryParse<AskJoobyConversationSearchState>(request.State, true, out var parsed)
                        && Enum.IsDefined(parsed)
                    ? parsed
                    : throw Invalid("AskJoobyConversationSearch.List", nameof(AskJoobyConversationSearchFilter.State),
                        AskJoobyConversationSearchResources.StateInvalid, "StateInvalid");
            }

            var textQuery = AskJoobyConversationSearchText.ToPrefixQuery(text);

            if (text.Length > 0 && textQuery.Length == 0)
            {
                return null;
            }

            return new SearchAskJoobyConversationsQueryFilterDto
            {
                TenantRegistryId = scope,
                TextQuery = textQuery,
                User = user,
                Automated = string.Equals(user, AutomatedUser, StringComparison.OrdinalIgnoreCase),
                OriginId = origin,
                From = request.From,
                To = request.To,
                State = state,
                Flagged = request.Flagged,
                GuardRejected = request.GuardRejected,
                AfterId = request.AfterId is > 0 ? request.AfterId : null
            };
        }

        private int? Scope(int? requested)
        {
            if (!permissionValidation.Landlord)
            {
                return requested is null || requested == tenantRegistryId
                    ? tenantRegistryId
                    : throw new NotFoundException(strings[AskJoobyConversationSearchResources.TenantNotFound]);
            }

            return requested;
        }

        private void AuditRead(string operation, SearchAskJoobyConversationsQueryDto row)
        {
            if (audit.IsInfoEnabled)
            {
                audit.Info($"area=AskJoobyConversationSearch op={operation} actor={userName} " +
                           $"tenant={tenantRegistryId} entityId={row.Id.ToString(CultureInfo.InvariantCulture)} " +
                           $"entityTenant={row.TenantRegistryId?.ToString(CultureInfo.InvariantCulture) ?? "-"} " +
                           $"owner={(row.OriginId > 1 ? AutomatedUser : row.CreatedUser ?? "-")} " +
                           $"runAs={(row.OriginId > 1 ? row.CreatedUser ?? "-" : "-")} deleted={row.IsDeleted}");
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.ActiveUser && permissionValidation.Validate(readPermissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", readPermissions)}]");
            }

            throw new ForbiddenException(strings[AskJoobyConversationSearchResources.PermissionDenied], readPermissions);
        }

        private DtoValidationException Invalid(string op, string propertyName, string resourceKey, string errorCode,
            params object[] arguments)
        {
            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: validation failed user={userName} props=[{propertyName}] code={errorCode}");
            }

            return new DtoValidationException(new ValidationResult(
            [
                new ValidationFailure(propertyName, string.Format(strings[resourceKey], arguments))
                {
                    ErrorCode = errorCode
                }
            ]));
        }
    }
}