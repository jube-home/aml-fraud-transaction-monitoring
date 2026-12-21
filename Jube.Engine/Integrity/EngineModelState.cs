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

namespace Jube.Engine.Integrity
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Data.Helpers;
    using Data.Query.ArchiveKeyLookup;
    using Dto.Options;
    using EntityAnalysisModelManager.EntityAnalysisModel;
    using EntityAnalysisModelManager.EntityAnalysisModel.Models;
    using Models;

    public sealed record EngineLoadedEntity(string Kind, int Id, string Name);

    public sealed record EngineModelState(
        string Instance,
        int EntityAnalysisModelId,
        int TenantRegistryId,
        bool Started,
        DateTime CapturedDate,
        IReadOnlyList<EngineLoadedEntity> Loaded,
        IReadOnlyList<EngineArchiveKey> ArchiveKeys = null);

    public static class EngineModelStateBuilder
    {
        public static EngineModelState FromModel(EntityAnalysisModel model, string instance, DateTime capturedDate)
        {
            ArgumentNullException.ThrowIfNull(model);

            var collections = model.Snapshot;
            List<EngineLoadedEntity> loaded =
            [
                .. collections.EntityAnalysisModelRequestXPaths.Select(x =>
                    new EngineLoadedEntity("RequestXPath", x.Id, x.Name)),
                .. collections.EntityAnalysisModelInlineFunctions.Select(x =>
                    new EngineLoadedEntity("InlineFunction", x.Id, x.Name)),
                .. collections.EntityAnalysisModelInlineScripts.Select(x =>
                    new EngineLoadedEntity("InlineScript", x.Id, x.Name)),
                .. collections.ModelGatewayRules.Select(x =>
                    new EngineLoadedEntity("GatewayRule", x.EntityAnalysisModelGatewayRuleId, x.Name)),
                .. collections.ModelAbstractionRules.Select(x =>
                    new EngineLoadedEntity("AbstractionRule", x.Id, x.Name)),
                .. collections.EntityAnalysisModelAbstractionCalculations.Select(x =>
                    new EngineLoadedEntity("AbstractionCalculation", x.Id, x.Name)),
                .. collections.ModelTtlCounters.Select(x =>
                    new EngineLoadedEntity("TtlCounter", x.Id, x.Name)),
                .. collections.EntityAnalysisModelSanctions.Select(x =>
                    new EngineLoadedEntity("Sanction", x.EntityAnalysisModelSanctionsId, x.Name)),
                .. collections.EntityAnalysisModelAdaptations.Select(x =>
                    new EngineLoadedEntity("HttpAdaptation", x.Id, x.Name)),
                .. collections.ModelActivationRules.Select(x =>
                    new EngineLoadedEntity("ActivationRule", x.Id, x.Name))
            ];

            return new EngineModelState(instance, model.Instance.Id, model.Instance.TenantRegistryId, model.Started,
                capturedDate, loaded,
                ArchiveKeysOf(collections, model.References.EntryName, model.References.ReferenceDateName));
        }

        private static List<EngineArchiveKey> ArchiveKeysOf(ModelSnapshot collections, string entryName,
            string referenceDateName)
        {
            var keys = new List<EngineArchiveKey>();
            var taken = new HashSet<string>(StringComparer.Ordinal);

            if (!string.IsNullOrEmpty(entryName))
            {
                taken.Add(entryName);
            }

            if (!string.IsNullOrEmpty(referenceDateName))
            {
                taken.Add(referenceDateName);
            }

            foreach (var xPath in collections.EntityAnalysisModelRequestXPaths.Where(x => x.Name != null))
            {
                taken.Add(xPath.Name);

                if (xPath.ReportTable)
                {
                    keys.Add(Declare(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, xPath.Guid, xPath.Name,
                        xPath.DataTypeId));
                }
            }

            keys.AddRange(from inlineFunction in collections.EntityAnalysisModelInlineFunctions
                where inlineFunction.Name != null && taken.Add(inlineFunction.Name) && inlineFunction.ReportTable
                select Declare(ArchiveKeySourceKind.EntityAnalysisModelInlineFunction, inlineFunction.Guid,
                    inlineFunction.Name, inlineFunction.ReturnDataTypeId));

            foreach (var inlineScript in collections.EntityAnalysisModelInlineScripts)
            {
                if (string.IsNullOrWhiteSpace(inlineScript.InlineScriptCode)
                    || !collections.InlineScriptRegistrationGuids.TryGetValue(inlineScript.Id,
                        out var registrationGuid))
                {
                    continue;
                }

                var properties = InlineScriptPropertyCache.PublicProperties(inlineScript.InlineScriptCode,
                    inlineScript.LanguageId == 2);

                foreach (var (name, property) in properties)
                {
                    if (!taken.Add(name))
                    {
                        continue;
                    }

                    if (property.ReportTable)
                    {
                        keys.Add(Declare(ArchiveKeySourceKind.EntityAnalysisModelInlineScript,
                            InlineScriptPropertyGuid.Of(registrationGuid, name), name, property.DataTypeId));
                    }
                }
            }

            keys.AddRange(collections.ModelAbstractionRules.Where(x => x.Name != null && x.ReportTable).Select(x =>
                Declare(ArchiveKeySourceKind.EntityAnalysisModelAbstractionRule, x.Guid, x.Name, null)));
            keys.AddRange(collections.ModelTtlCounters.Where(x => x.Name != null && x.ReportTable).Select(x =>
                Declare(ArchiveKeySourceKind.EntityAnalysisModelTtlCounter, x.Guid, x.Name, null)));
            keys.AddRange(collections.EntityAnalysisModelAbstractionCalculations
                .Where(x => x.Name != null && x.ReportTable).Select(x =>
                    Declare(ArchiveKeySourceKind.EntityAnalysisModelAbstractionCalculation, x.Guid, x.Name, null)));
            keys.AddRange(collections.EntityAnalysisModelAdaptations.Where(x => x.Name != null && x.ReportTable)
                .Select(x => Declare(ArchiveKeySourceKind.EntityAnalysisModelHttpAdaptation, x.Guid, x.Name, null)));
            keys.AddRange(collections.ModelActivationRules.Where(x => x.Name != null && x.ReportTable).Select(x =>
                Declare(ArchiveKeySourceKind.EntityAnalysisModelActivationRule, x.Guid, x.Name, null)));

            return keys;
        }

        public static EngineArchiveKey Declare(ArchiveKeySourceKind kind, Guid guid, string name, int? dataTypeId)
        {
            var descriptor = ArchiveKeyKindDescriptor.For(kind);

            return new EngineArchiveKey((int)kind, guid, ArchiveKeyKindDescriptor.KeyOf(name),
                descriptor.ProcessingTypeId,
                (int)descriptor.ValueColumn(dataTypeId), descriptor.DataTypeId(dataTypeId),
                descriptor.PathSegments(name), (int)descriptor.Extraction);
        }
    }
}