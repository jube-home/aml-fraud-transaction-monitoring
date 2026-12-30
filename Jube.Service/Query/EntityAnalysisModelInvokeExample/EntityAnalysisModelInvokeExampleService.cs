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

using System.ComponentModel;
using System.Net.Http.Headers;
using System.Text;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;
using Jube.Resources;
using Jube.Service.Exceptions.Query.EntityAnalysisModelInvokeExample;
using Jube.Service.Observability;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Security;
using Jube.Validations.Query.EntityAnalysisModelInvokeExample;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Query.EntityAnalysisModelInvokeExample
{
    public sealed class EntityAnalysisModelInvokeExampleService
    {
        public const string ProxySetting = "EnableModelTestRequestProxy";
        public const string ProxyStubSetting = "ModelTestRequestProxyStub";
        public const int CallbackTimeoutSeconds = 10;
        private const string InvokePath = "/api/Invoke/EntityAnalysisModel/";
        private const int DefaultMaximumRequestBytes = 4000;
        private const int MaximumCredentialLength = 8192;
        private static readonly int[] permissions = [97];

        private readonly ILog auditLog;
        private readonly DynamicEnvironment.DynamicEnvironment dynamicEnvironment;
        private readonly EntityAnalysisModelRepository entityAnalysisModelRepository;
        private readonly ILog log;
        private readonly PermissionValidation permissionValidation;
        private readonly InvokeExampleRelay relay;
        private readonly EntityAnalysisModelRequestXpathRepository requestXpathRepository;
        private readonly IServiceChangeBus serviceChangeBus;
        private readonly IStringLocalizer strings;
        private readonly int tenantRegistryId;
        private readonly string userName;
        private readonly EntityAnalysisModelInvokeExampleRelayRequestDtoValidator validator;

        private EntityAnalysisModelInvokeExampleService(DbContext dbContext, string userName, int tenantRegistryId,
            PermissionValidation permissionValidation, ILog log, ILog auditLog, IServiceChangeBus serviceChangeBus,
            IStringLocalizer strings, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            InvokeExampleRelay relay)
        {
            this.log = log;
            this.auditLog = auditLog;
            this.serviceChangeBus = serviceChangeBus;
            this.strings = strings;
            this.userName = userName;
            this.tenantRegistryId = tenantRegistryId;
            this.permissionValidation = permissionValidation;
            this.dynamicEnvironment = dynamicEnvironment;
            this.relay = relay;
            validator = new EntityAnalysisModelInvokeExampleRelayRequestDtoValidator(strings);
            entityAnalysisModelRepository = new EntityAnalysisModelRepository(dbContext, tenantRegistryId);
            requestXpathRepository = new EntityAnalysisModelRequestXpathRepository(dbContext, tenantRegistryId);
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static Task<EntityAnalysisModelInvokeExampleService> CreateAsync(DbContext dbContext, string? userName,
            ILog log, IStringLocalizerFactory stringLocalizerFactory, IServiceChangeBus serviceChangeBus,
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment, CancellationToken token = default)
        {
            return CreateAsync(dbContext, userName, log, stringLocalizerFactory, serviceChangeBus,
                dynamicEnvironment, LogManager.GetLogger("Jube.Audit"), InvokeExampleRelay.Default, token);
        }

        internal static async Task<EntityAnalysisModelInvokeExampleService> CreateAsync(DbContext dbContext,
            string? userName, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            ILog auditLog, InvokeExampleRelay relay, CancellationToken token = default)
        {
            var strings = stringLocalizerFactory.Create(typeof(EntityAnalysisModelInvokeExampleResources));

            if (string.IsNullOrWhiteSpace(userName))
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn("EntityAnalysisModelInvokeExample.Create: no authenticated user; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelInvokeExampleResources.NotAuthenticated]);
            }

            var resolvedTenantRegistryId = await UserInTenantRepository
                .GetTenantRegistryIdAsync(dbContext, userName, token).ConfigureAwait(false);

            if (resolvedTenantRegistryId is null)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"EntityAnalysisModelInvokeExample.Create: user '{userName}' resolves to no tenant; refusing.");
                }

                throw new NotAuthenticatedException(
                    strings[EntityAnalysisModelInvokeExampleResources.NotAuthenticated]);
            }

            var permissionValidation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return new EntityAnalysisModelInvokeExampleService(dbContext, userName, resolvedTenantRegistryId.Value,
                permissionValidation, log, auditLog, serviceChangeBus, strings, dynamicEnvironment, relay);
        }

        [Description("Builds an example invoke request body for an Entity Analysis Model from its active Request " +
                     "XPaths, and says how a test request would be sent.")]
        public async Task<EntityAnalysisModelInvokeExampleDto> GetAsync(int entityAnalysisModelId,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelInvokeExample", "Get", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            EnsurePermitted("EntityAnalysisModelInvokeExample.Get");

            var model = await ModelAsync(entityAnalysisModelId, token).ConfigureAwait(false);
            var xml = model.EntryPayloadLocationTypeId == (byte)PayloadFormat.Xml;

            var fields = (await requestXpathRepository
                    .GetByEntityAnalysisModelIdOrderByIdAsync(model.Id, false, token).ConfigureAwait(false))
                .Where(w => w.Active == 1)
                .Select(EntityAnalysisModelInvokeExampleMapper.ToField)
                .ToList();

            var maximumBytes = int.TryParse(dynamicEnvironment.AppSettings("MaxInvokeControllerRequestBytes"),
                out var configured) && configured > 0
                ? configured
                : DefaultMaximumRequestBytes;

            var fromClock = model.ReferenceDatePayloadLocationTypeId == 3;

            var example = InvokeExampleBuilder.Build(xml, fields, model.EntryXPath,
                fromClock ? null : model.ReferenceDateXPath, DateTime.UtcNow, Guid.NewGuid(), maximumBytes);

            var enableProxy = ProxyEnabled();

            return EntityAnalysisModelInvokeExampleMapper.ToDto(model, example, ContentTypeOf(model),
                InvokePath + model.Guid, maximumBytes, enableProxy, enableProxy ? ProxyStub() : null);
        }

        [Description("Relays a test invoke request to the configured address and returns the response.")]
        public async Task<EntityAnalysisModelInvokeExampleRelayResponseDto> RelayAsync(int entityAnalysisModelId,
            EntityAnalysisModelInvokeExampleRelayRequestDto model, InvokeRelayCredential credential,
            CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelInvokeExample", "Relay", userName, tenantRegistryId,
                auditLog, log, serviceChangeBus);

            EnsurePermitted("EntityAnalysisModelInvokeExample.Relay");

            var stub = RequireStub();
            var results = await validator.ValidateAsync(model, token).ConfigureAwait(false);

            if (!results.IsValid)
            {
                throw new DtoValidationException(results);
            }

            EnsureSendable(credential);

            var entityAnalysisModel = await ModelAsync(entityAnalysisModelId, token).ConfigureAwait(false);

            using var request = new HttpRequestMessage(HttpMethod.Post,
                stub + InvokePath + entityAnalysisModel.Guid + (model.Async ? "/Async" : string.Empty));

            request.Content = new ByteArrayContent(Encoding.UTF8.GetBytes(model.Body));
            request.Content.Headers.ContentType = new MediaTypeHeaderValue(ContentTypeOf(entityAnalysisModel));
            Authenticate(request, credential);

            if (!string.IsNullOrEmpty(model.IdempotencyKey))
            {
                request.Headers.TryAddWithoutValidation("Idempotency-Key", model.IdempotencyKey);
            }

            return await relay.SendAsync(request, token).ConfigureAwait(false);
        }

        [Description("Relays the collection of an asynchronous test invoke response from the configured address.")]
        public async Task<EntityAnalysisModelInvokeExampleRelayResponseDto> RelayCallbackAsync(
            int entityAnalysisModelId,
            Guid entryGuid, InvokeRelayCredential credential, CancellationToken token = default)
        {
            using var op = OperationScope.Start("EntityAnalysisModelInvokeExample", "RelayCallback", userName,
                tenantRegistryId, auditLog, log, serviceChangeBus);

            EnsurePermitted("EntityAnalysisModelInvokeExample.RelayCallback");

            var stub = RequireStub();
            EnsureSendable(credential);
            await ModelAsync(entityAnalysisModelId, token).ConfigureAwait(false);

            using var request = new HttpRequestMessage(HttpMethod.Get,
                $"{stub}{InvokePath}Callback/{entryGuid}?timeout={CallbackTimeoutSeconds}");

            Authenticate(request, credential);

            return await relay.SendAsync(request, token).ConfigureAwait(false);
        }

        private async Task<Data.Poco.EntityAnalysisModel> ModelAsync(int entityAnalysisModelId, CancellationToken token)
        {
            var model = await entityAnalysisModelRepository.GetByIdAsync(entityAnalysisModelId, token)
                .ConfigureAwait(false);

            if (model == null || model.Deleted == 1)
            {
                throw new NotFoundException(strings[EntityAnalysisModelInvokeExampleResources.ModelNotFound]);
            }

            return model;
        }

        private static string ContentTypeOf(Data.Poco.EntityAnalysisModel model)
        {
            return model.EntryPayloadLocationTypeId == (byte)PayloadFormat.Xml
                ? "application/xml"
                : "application/json";
        }

        private bool ProxyEnabled()
        {
            return "True".Equals(dynamicEnvironment.AppSettings(ProxySetting), StringComparison.OrdinalIgnoreCase);
        }

        private string? ProxyStub()
        {
            var value = dynamicEnvironment.AppSettings(ProxyStubSetting)?.Trim();

            if (!Uri.TryCreate(value, UriKind.Absolute, out var uri)
                || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps)
                || uri.UserInfo.Length > 0 || uri.Query.Length > 0 || uri.Fragment.Length > 0)
            {
                return null;
            }

            return value.TrimEnd('/');
        }

        private string RequireStub()
        {
            if (!ProxyEnabled())
            {
                throw new NotFoundException(strings[EntityAnalysisModelInvokeExampleResources.RelayNotEnabled]);
            }

            return ProxyStub() ?? throw Invalid(ProxyStubSetting,
                EntityAnalysisModelInvokeExampleResources.RelayNotConfigured);
        }

        private void EnsureSendable(InvokeRelayCredential credential)
        {
            if (credential.Value is { } value
                && (value.Length > MaximumCredentialLength || value.Any(c => c is < ' ' or > '~')))
            {
                throw Invalid(nameof(InvokeRelayCredential.Value),
                    EntityAnalysisModelInvokeExampleResources.CredentialInvalid);
            }
        }

        private DtoValidationException Invalid(string property, string key)
        {
            return new DtoValidationException(new ValidationResult([
                new ValidationFailure(property, strings[key]) { ErrorCode = key }
            ]));
        }

        private static void Authenticate(HttpRequestMessage request, InvokeRelayCredential credential)
        {
            if (string.IsNullOrEmpty(credential.Value))
            {
                return;
            }

            if (credential.Session)
            {
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", credential.Value);
            }
            else
            {
                request.Headers.TryAddWithoutValidation("X-API-KEY", credential.Value);
            }
        }

        private void EnsurePermitted(string op)
        {
            if (permissionValidation.Validate(permissions))
            {
                return;
            }

            if (log.IsWarnEnabled)
            {
                log.Warn($"{op}: permission denied user={userName} specs=[{string.Join(",", permissions)}]");
            }

            throw new ForbiddenException(strings[EntityAnalysisModelInvokeExampleResources.PermissionDenied],
                permissions);
        }
    }
}