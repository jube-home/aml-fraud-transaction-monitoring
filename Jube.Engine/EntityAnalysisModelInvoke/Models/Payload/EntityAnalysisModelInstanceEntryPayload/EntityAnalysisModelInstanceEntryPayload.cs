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

using System;
using System.Collections.Generic;
using System.Xml;
using Jube.Data.Poco;
using Jube.Dto.Hold;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.Logs;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.ResponseTime;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance;
using Jube.Engine.EntityAnalysisModelManager.BackgroundTasks.TaskStarters.Archiver;
using Jube.GraphRecallProtocol;
using Jube.HttpAdaptationProtocol;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

using Svirfd;

using System.Linq;

namespace Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload
{
    using Adaptation = Adaptation;

    public class EntityAnalysisModelInstanceEntryPayload
    {
        private JObject jObject;
        private Func<JObject> jObjectSource;
        private XmlDocument xmlDocument;
        private Func<XmlDocument> xmlDocumentSource;

        [JsonProperty(Order = 1)] public DictionaryNoBoxing<string> Payload { get; set; }
        [JsonProperty(Order = 2)] public ResponseElevation ResponseElevation { get; set; } = new();
        [JsonProperty(Order = 3)] public string EntityAnalysisModelInstanceName { get; set; }
        [JsonProperty(Order = 4)] public double R { get; set; }
        [JsonProperty(Order = 5)] public DateTime CreatedDate { get; set; }
        [JsonProperty(Order = 6)] public Guid EntityAnalysisModelGuid { get; set; }
        [JsonProperty(Order = 7)] public string EntityAnalysisModelName { get; set; }
        [JsonProperty(Order = 8)] public Guid EntityAnalysisModelInstanceGuid { get; set; }
        [JsonProperty(Order = 9)] public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }
        [JsonProperty(Order = 10)] public string EntityInstanceEntryId { get; set; }
        [JsonProperty(Order = 11)] public double ResponseElevationLimit { get; set; }
        [JsonProperty(Order = 12)] public DateTime ReferenceDate { get; set; }
        [JsonProperty(Order = 13)] public int? EntityAnalysisModelReprocessingRuleInstanceId { get; set; }
        [JsonProperty(Order = 14)] public DateTime ArchiveEnqueueDate { get; set; }
        [JsonProperty(Order = 15)] public bool MatchedGatewayRule { get; set; }
        [JsonProperty(Order = 16)] public int? PrevailingEntityAnalysisModelActivationRuleId { get; set; }
        [JsonProperty(Order = 17)] public string PrevailingEntityAnalysisModelActivationRuleName { get; set; }
        [JsonProperty(Order = 18)] public int EntityAnalysisModelActivationRuleCount { get; set; }
        [JsonProperty(Order = 19)] public PooledDictionary<string, double> Dictionary { get; set; }
        [JsonProperty(Order = 20)] public PooledDictionary<string, double> TtlCounter { get; set; }
        [JsonProperty(Order = 21)] public PooledDictionary<string, double> Sanction { get; set; }
        [JsonProperty(Order = 22)] public PooledDictionary<string, double> Abstraction { get; set; }
        [JsonProperty(Order = 23)] public PooledDictionary<string, double> AbstractionCalculation { get; set; }
        [JsonProperty(Order = 24)] public PooledDictionary<string, Adaptation> HttpAdaptation { get; set; }
        [JsonProperty(Order = 25)] public PooledDictionary<string, double> ExhaustiveAdaptation { get; set; }

        [JsonProperty(Order = 26)]
        public PooledDictionary<string, EntityModelActivationRulePayload> Activation { get; set; }

        [JsonProperty("sanctionMatch", Order = 41, NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, List<SanctionMatchDetail>> SanctionMatch { get; set; }

        [JsonProperty("shadowActivation", Order = 40, NullValueHandling = NullValueHandling.Ignore)]
        public Dictionary<string, EntityModelActivationRulePayload> ShadowActivation { get; set; }

        [JsonProperty(Order = 27)] public CreateCase CreateCase { get; set; }
        [JsonProperty(Order = 28)] public string[] Tag { get; set; }
        [JsonProperty(Order = 29)] public InvocationLog Logs { get; set; }
        [JsonProperty(Order = 30)] public InvokeTaskPerformance InvokeTaskPerformance { get; set; }
        [JsonProperty(Order = 31)] public ResponseTimePipeline ResponseTimePipeline { get; set; }
        [JsonProperty(Order = 32)] public bool IsSampled { get; set; }
        [JsonProperty(Order = 33)] public bool ImplicitAsyncTimedOut { get; set; }
        [JsonProperty(Order = 34)] public PooledDictionary<string, double> AdvancedAnalyticsAdaptation { get; set; }
        [JsonProperty(Order = 35)] public PooledDictionary<string, Adaptation> ExhaustiveAdaptationDetail { get; set; }

        [JsonProperty(Order = 36)]
        public PooledDictionary<string, Adaptation> AdvancedAnalyticsAdaptationDetail { get; set; }

        [JsonProperty(Order = 37, NullValueHandling = NullValueHandling.Ignore)]
        public ResponseHold Hold { get; set; }

        [JsonProperty(Order = 38)]
        [JsonConverter(typeof(GraphArchiveJsonConverter))]
        public PooledDictionary<string, GraphEntity> Graph { get; set; }

        [JsonIgnore] public PooledDictionary<string, IpResponse> Svirfd { get; set; }
        [JsonIgnore] public HashSet<string> SvirfdArchiveNames { get; set; }

        [JsonProperty("svirfd", Order = 39)]
        [JsonConverter(typeof(SvirfdArchiveJsonConverter))]
        public IReadOnlyDictionary<string, IpResponse> SvirfdArchive =>
            Svirfd == null || SvirfdArchiveNames == null
                ? null
                : Svirfd.Where(p => SvirfdArchiveNames.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);

        [JsonIgnore] public byte[] ArchiveJson { get; set; }
        [JsonIgnore] public byte[] ResponseJson { get; set; }
        [JsonIgnore] public byte[] ResponseBody { get; set; }
        [JsonIgnore] public string ResponseContentType { get; set; }
        [JsonIgnore] public List<ArchiveKey> ArchiveKeys { get; set; }
        [JsonIgnore] public ReprocessingArchiveBatch ReprocessingArchiveBatch { get; set; }
        [JsonIgnore] public bool EnableRdbmsArchive { get; init; }
        [JsonIgnore] public int EntityAnalysisModelId { get; init; }
        [JsonIgnore] public int TenantRegistryId { get; init; }
        [JsonIgnore]
        public JObject JObject
        {
            get
            {
                var source = jObjectSource;

                if (jObject != null || source == null)
                {
                    return jObject;
                }

                jObject = source();
                jObjectSource = null;

                return jObject;
            }
            set
            {
                jObject = value;
                jObjectSource = null;
            }
        }

        public void DeferJObject(Func<JObject> source)
        {
            jObject = null;
            jObjectSource = source;
        }

        [JsonIgnore]
        public XmlDocument XmlDocument
        {
            get
            {
                var source = xmlDocumentSource;

                if (xmlDocument != null || source == null)
                {
                    return xmlDocument;
                }

                xmlDocument = source();
                xmlDocumentSource = null;

                return xmlDocument;
            }
            set
            {
                xmlDocument = value;
                xmlDocumentSource = null;
            }
        }

        public void DeferXmlDocument(Func<XmlDocument> source)
        {
            xmlDocument = null;
            xmlDocumentSource = source;
        }
    }
}