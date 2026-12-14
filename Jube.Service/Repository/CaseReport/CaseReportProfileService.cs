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

using Jube.Service.Agent.Models;
using System.ComponentModel;
using FluentValidation.Results;
using Jube.Resources;
using Microsoft.Extensions.Localization;
using Jube.Service.Exceptions.Repository.CaseReport;
using System.Text.Json;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Repository.CaseReport;
using Jube.Service.RegulatoryReport;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Repository.CaseReport
{
    public sealed class CaseReportProfileService
    {
        public const int MaximumName = 100;
        public const int MaximumDescription = 500;
        public const int MaximumDocuments = 20;
        public const int MaximumDocumentCharacters = 2_000_000;
        private static readonly int[] listPermissions = [75, 76, 77];
        private static readonly int[] importPermissions = [76];

        private readonly DbContext dbContext;
        private readonly string userName;
        private readonly int tenantRegistryId;
        private readonly PermissionValidation permissionValidation;
        private readonly ILog log;
        private readonly ILog auditLog;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;

        private CaseReportProfileService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings)
        {
            this.strings = strings;
            this.dbContext = dbContext;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
        }

        public static IReadOnlyList<int> RequiredPermissions => listPermissions;

        public static IReadOnlyList<int> ImportPermissions => importPermissions;

        public static Task<CaseReportProfileService> CreateAsync(DbContext dbContext, string? userName, ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                LogManager.GetLogger("Jube.Audit"), token);
        }

        internal static async Task<CaseReportProfileService> CreateAsync(DbContext dbContext, string? userName,
            ILog log,
            IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus, ILog auditLog,
            CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(CaseReportProfileResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("CaseReportProfile.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseReportProfileResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"CaseReportProfile.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(strings[CaseReportProfileResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new CaseReportProfileService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log,
                auditLog, serviceChangeBus, strings);
        }

        [Description("Lists the report profiles a regulatory report can be started from, each with its name, " +
                     "current version and description.")]
        [ServiceOperation("CaseReportProfileList", OperationKind.Read, Idempotent = true)]
        public async Task<List<CaseReportProfileSummaryDto>> ListAsync(CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReportProfile", "List", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReportProfile.List", listPermissions);

                return
                [
                    .. (await new CaseReportProfileRepository(dbContext, tenantRegistryId)
                        .GetLastOrderByNameAsync(token)
                        .ConfigureAwait(false))
                    .Select(p => new CaseReportProfileSummaryDto
                        { Name = p.Name, Version = p.Version, Description = p.Description })
                ];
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
                log.Error($"CaseReportProfile.List: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Returns one report profile's template, schema documents and code lists at its current " +
                     "version.")]
        [ServiceOperation("CaseReportProfileGet", OperationKind.Read, Idempotent = true)]
        public async Task<CaseReportProfileDto> GetAsync(
            [Description("Name of the profile, as listed by CaseReportProfileList.")]
            string? name,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReportProfile", "Get", userName, tenantRegistryId, auditLog, log,
                serviceChangeBus);

            try
            {
                EnsurePermitted("CaseReportProfile.Get", importPermissions);

                var row = string.IsNullOrWhiteSpace(name)
                    ? null
                    : await new CaseReportProfileRepository(dbContext, tenantRegistryId)
                        .GetLastByNameAsync(name.Trim(), token)
                        .ConfigureAwait(false);

                if (row is null)
                {
                    throw new NotFoundException(strings[CaseReportProfileResources.ProfileNotFound]);
                }

                return new CaseReportProfileDto
                {
                    Name = row.Name,
                    Version = row.Version,
                    Description = row.Description,
                    TemplateXml = row.TemplateXml,
                    SchemaDocuments =
                        JsonSerializer.Deserialize<Dictionary<string, string?>>(row.SchemaDocumentsJson) ?? [],
                    CodeLists = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(
                        row.CodeListsJson) ?? [],
                    CreatedUser = row.CreatedUser,
                    CreatedDate = CaseReportMapper.Utc(row.CreatedDate)
                };
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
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
                log.Error($"CaseReportProfile.Get: unexpected failure user={userName}", ex);
                throw;
            }
        }

        [Description("Imports a report profile (the FIU template, its XSD schemas and code lists) as a new " +
                     "version of the profile of that name; earlier versions stay in use by reports already " +
                     "started on them.")]
        [ServiceOperation("CaseReportProfileImport", OperationKind.Write)]
        public async Task<CaseReportProfileResultDto> ImportAsync(
            [Description(
                "The profile: its name (at most 100 characters), description, template XML, the schema documents as file name to XSD text (at least one) and the code lists.")]
            CaseReportProfileDto? model,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("CaseReportProfile", "Import", userName, tenantRegistryId, auditLog,
                log, serviceChangeBus);

            try
            {
                ArgumentNullException.ThrowIfNull(model);
                EnsurePermitted("CaseReportProfile.Import", importPermissions);

                if (string.IsNullOrWhiteSpace(model.Name) || model.Name.Length > MaximumName)
                {
                    throw Invalid("CaseReportProfile.Import", nameof(CaseReportProfileDto.Name),
                        CaseReportProfileResources.ProfileInvalid, "NameInvalid");
                }

                if (model.Description is { Length: > MaximumDescription })
                {
                    throw Invalid("CaseReportProfile.Import", nameof(CaseReportProfileDto.Description),
                        CaseReportProfileResources.ProfileInvalid, "DescriptionMaximumLength");
                }

                if (string.IsNullOrWhiteSpace(model.TemplateXml)
                    || model.TemplateXml.Length > ReportProfile.MaximumTemplateCharacters)
                {
                    throw Invalid("CaseReportProfile.Import", nameof(CaseReportProfileDto.TemplateXml),
                        CaseReportProfileResources.ProfileInvalid, "TemplateXmlInvalid");
                }

                if (model.SchemaDocuments is null || model.SchemaDocuments.Count is 0 or > MaximumDocuments
                                                  || model.SchemaDocuments.Values.Any(a =>
                                                      a is null || a.Length > MaximumDocumentCharacters))
                {
                    throw Invalid("CaseReportProfile.Import", nameof(CaseReportProfileDto.SchemaDocuments),
                        CaseReportProfileResources.ProfileInvalid, "SchemaDocumentsInvalid");
                }

                var profile = new ReportProfile(model.Name.Trim(), model.TemplateXml,
                    model.SchemaDocuments.ToDictionary(k => k.Key, v => v.Value ?? string.Empty),
                    model.CodeLists.ToDictionary(k => k.Key, IReadOnlyDictionary<string, string> (v) => v.Value),
                    model.Description);

                var issues = ReportBuilder.CheckProfile(profile);

                if (issues.Count > 0)
                {
                    return new CaseReportProfileResultDto { Issues = [.. issues.Select(CaseReportMapper.ToDto)] };
                }

                var repository = new CaseReportProfileRepository(dbContext, tenantRegistryId);
                var current = await repository.GetLastByNameAsync(profile.Name, token).ConfigureAwait(false);

                var row = new CaseReportProfile
                {
                    TenantRegistryId = tenantRegistryId,
                    Name = profile.Name,
                    Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
                    TemplateXml = model.TemplateXml,
                    SchemaDocumentsJson = JsonSerializer.Serialize(model.SchemaDocuments),
                    CodeListsJson = JsonSerializer.Serialize(model.CodeLists),
                    CreatedUser = userName
                };

                if (!await repository.InsertAsync(row, current?.Version ?? 0, token).ConfigureAwait(false))
                {
                    throw new ConflictException(strings[CaseReportProfileResources.ProfileChangedByAnotherUser]);
                }

                op.Entity(tenantRegistryId);
                op.Version(row.Version);
                op.Created();

                return new CaseReportProfileResultDto { Valid = true, Version = row.Version };
            }
            catch (ForbiddenException)
            {
                op.Outcome("forbidden");
                throw;
            }
            catch (DtoValidationException)
            {
                op.Outcome("invalid");
                throw;
            }
            catch (NotFoundException)
            {
                op.Outcome("not_found");
                throw;
            }
            catch (ConflictException)
            {
                op.Outcome("conflict");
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
                log.Error($"CaseReportProfile.Import: unexpected failure user={userName}", ex);
                throw;
            }
        }

        private void EnsurePermitted(string op, int[] required)
        {
            if (permissionValidation.Validate(required))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", required)}]");
            }

            throw new ForbiddenException(strings[CaseReportProfileResources.PermissionDenied], required);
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