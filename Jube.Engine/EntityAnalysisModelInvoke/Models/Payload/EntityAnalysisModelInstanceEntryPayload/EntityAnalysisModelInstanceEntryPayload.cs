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

using MessagePack;
using System;
using System.Collections.Generic;
using System.Xml;
using Jube.Data.Poco;
using Jube.Dto.Hold;
using Jube.Dictionary;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Replay;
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

    [MessagePackObject]
    public class EntityAnalysisModelInstanceEntryPayload
    {
        private JObject jObject;
        private Func<JObject> jObjectSource;
        private XmlDocument xmlDocument;
        private Func<XmlDocument> xmlDocumentSource;

        [Key(0)]
        [JsonProperty(Order = 1)] public DictionaryNoBoxing<string> Payload { get; set; }
        [Key(1)]
        [JsonProperty(Order = 2)] public ResponseElevation ResponseElevation { get; set; } = new();
        [Key(2)]
        [JsonProperty(Order = 3)] public string EntityAnalysisModelInstanceName { get; set; }
        [Key(3)]
        [JsonProperty(Order = 4)] public double R { get; set; }
        [Key(4)]
        [JsonProperty(Order = 5)] public DateTime CreatedDate { get; set; }
        [Key(5)]
        [JsonProperty(Order = 6)] public Guid EntityAnalysisModelGuid { get; set; }
        [Key(6)]
        [JsonProperty(Order = 7)] public string EntityAnalysisModelName { get; set; }
        [Key(7)]
        [JsonProperty(Order = 8)] public Guid EntityAnalysisModelInstanceGuid { get; set; }
        [Key(8)]
        [JsonProperty(Order = 9)] public Guid EntityAnalysisModelInstanceEntryGuid { get; set; }
        [Key(9)]
        [JsonProperty(Order = 10)] public string EntityInstanceEntryId { get; set; }
        [Key(10)]
        [JsonProperty(Order = 11)] public double ResponseElevationLimit { get; set; }
        [Key(11)]
        [JsonProperty(Order = 12)] public DateTime ReferenceDate { get; set; }
        [Key(12)]
        [JsonProperty(Order = 13)] public int? EntityAnalysisModelReprocessingRuleInstanceId { get; set; }
        [Key(13)]
        [JsonProperty(Order = 14)] public DateTime ArchiveEnqueueDate { get; set; }
        [Key(14)]
        [JsonProperty(Order = 15)] public bool MatchedGatewayRule { get; set; }
        [Key(15)]
        [JsonProperty(Order = 16)] public int? PrevailingEntityAnalysisModelActivationRuleId { get; set; }
        [Key(16)]
        [JsonProperty(Order = 17)] public string PrevailingEntityAnalysisModelActivationRuleName { get; set; }
        [Key(17)]
        [JsonProperty(Order = 18)] public int EntityAnalysisModelActivationRuleCount { get; set; }
        [Key(18)]
        [JsonProperty(Order = 19)] public PooledDictionary<string, double> Dictionary { get; set; }
        [Key(19)]
        [JsonProperty(Order = 20)] public PooledDictionary<string, double> TtlCounter { get; set; }
        [Key(20)]
        [JsonProperty(Order = 21)] public PooledDictionary<string, double> Sanction { get; set; }
        [Key(21)]
        [JsonProperty(Order = 22)] public PooledDictionary<string, double> Abstraction { get; set; }
        [Key(22)]
        [JsonProperty(Order = 23)] public PooledDictionary<string, double> AbstractionCalculation { get; set; }
        [Key(23)]
        [JsonProperty(Order = 24)] public PooledDictionary<string, Adaptation> HttpAdaptation { get; set; }
        [Key(24)]
        [JsonProperty(Order = 25)] public PooledDictionary<string, double> ExhaustiveAdaptation { get; set; }

        [JsonProperty(Order = 26)]
        [Key(25)]
        public PooledDictionary<string, EntityModelActivationRulePayload> Activation { get; set; }

        [JsonProperty("sanctionMatch", Order = 41, NullValueHandling = NullValueHandling.Ignore)]
        [Key(26)]
        public Dictionary<string, List<SanctionMatchDetail>> SanctionMatch { get; set; }

        [JsonProperty("shadowActivation", Order = 40, NullValueHandling = NullValueHandling.Ignore)]
        [Key(27)]
        public Dictionary<string, EntityModelActivationRulePayload> ShadowActivation { get; set; }

        [JsonProperty("thresholdBreach", Order = 43, NullValueHandling = NullValueHandling.Ignore)]
        [Key(28)]
        public Dictionary<string, bool> ThresholdBreach { get; set; }

        [Key(29)]
        [JsonIgnore] public ICollection<string> ThresholdBreached { get; set; } = Array.Empty<string>();

        [Key(30)]
        [JsonProperty(Order = 27)] public CreateCase CreateCase { get; set; }
        [Key(31)]
        [JsonProperty(Order = 28)] public string[] Tag { get; set; }
        [Key(32)]
        [JsonProperty(Order = 29)] public InvocationLog Logs { get; set; }
        [Key(33)]
        [JsonProperty(Order = 30)] public InvokeTaskPerformance InvokeTaskPerformance { get; set; }
        [Key(34)]
        [JsonProperty(Order = 31)] public ResponseTimePipeline ResponseTimePipeline { get; set; }
        [Key(35)]
        [JsonProperty(Order = 32)] public bool IsSampled { get; set; }
        [Key(36)]
        [JsonProperty(Order = 33)] public bool ImplicitAsyncTimedOut { get; set; }
        [Key(37)]
        [JsonProperty(Order = 34)] public PooledDictionary<string, double> AdvancedAnalyticsAdaptation { get; set; }
        [Key(38)]
        [JsonProperty(Order = 35)] public PooledDictionary<string, Adaptation> ExhaustiveAdaptationDetail { get; set; }

        [JsonProperty(Order = 36)]
        [Key(39)]
        public PooledDictionary<string, Adaptation> AdvancedAnalyticsAdaptationDetail { get; set; }

        [JsonProperty(Order = 37, NullValueHandling = NullValueHandling.Ignore)]
        [Key(40)]
        public ResponseHold Hold { get; set; }

        [Key(41)]
        [JsonProperty(Order = 42)] public int ResponseElevationOutcomeId { get; set; }

        [Key(42)]
        [JsonIgnore] public PooledDictionary<string, GraphEntity> Graph { get; set; }

        [JsonProperty("graph", Order = 38, NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(GraphArchiveJsonConverter))]
        [IgnoreMember]
        public PooledDictionary<string, GraphEntity> GraphArchive =>
            Graph != null && Graph.Any(p => p.Value is { ReportTable: true }) ? Graph : null;

        [Key(43)]
        [JsonIgnore] public PooledDictionary<string, IpResponse> Svirfd { get; set; }
        [Key(44)]
        [JsonIgnore] public HashSet<string> SvirfdArchiveNames { get; set; }

        [JsonProperty("svirfd", Order = 39, NullValueHandling = NullValueHandling.Ignore)]
        [JsonConverter(typeof(SvirfdArchiveJsonConverter))]
        [IgnoreMember]
        public IReadOnlyDictionary<string, IpResponse> SvirfdArchive =>
            Svirfd == null || SvirfdArchiveNames is not { Count: > 0 }
                ? null
                : Svirfd.Where(p => SvirfdArchiveNames.Contains(p.Key)).ToDictionary(p => p.Key, p => p.Value);

        [IgnoreMember]
        [JsonIgnore] public byte[] ArchiveJson { get; set; }
        [IgnoreMember]
        [JsonIgnore] public byte[] ResponseJson { get; set; }
        [IgnoreMember]
        [JsonIgnore] public byte[] ResponseBody { get; set; }
        [IgnoreMember]
        [JsonIgnore] public string ResponseContentType { get; set; }
        [Key(45)]
        [JsonIgnore] public List<ArchiveKey> ArchiveKeys { get; set; }
        [IgnoreMember]
        [JsonIgnore] public ReprocessingArchiveBatch ReprocessingArchiveBatch { get; set; }
        [IgnoreMember]
        [JsonIgnore] public ReplayArchivedTransaction ArchivedTransaction { get; set; }
        [IgnoreMember]
        [JsonIgnore] public ReplayAbstractionCoverage AbstractionCoverage { get; set; }
        [IgnoreMember]
        [JsonIgnore] public bool PartialHistory { get; set; }
        [Key(46)]
        [JsonIgnore] public bool EnableRdbmsArchive { get; init; }
        [Key(47)]
        [JsonIgnore] public int EntityAnalysisModelId { get; init; }
        [Key(48)]
        [JsonIgnore] public int TenantRegistryId { get; init; }
        [JsonIgnore]
        [Key(49)]
        public DateTime QueuedDate { get; set; }

        [JsonIgnore]
        [IgnoreMember]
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
        [IgnoreMember]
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