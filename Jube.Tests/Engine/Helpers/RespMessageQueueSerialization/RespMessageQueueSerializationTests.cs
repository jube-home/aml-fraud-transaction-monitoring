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
using System.Linq;
using System.Reflection;
using System.Text;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dictionary;
using Jube.Engine.BackgroundTasks.TaskStarters.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.EntityAnalysisModelInvoke.Models.CaseManagement;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
using Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.ResponseTime;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.RespMessageQueueSerialization;
using Jube.Test.Engine.Helpers.RespMessageQueueSerialization.Models;
using MessagePack;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Svirfd;
using Xunit;
using JsonIgnoreAttribute = Newtonsoft.Json.JsonIgnoreAttribute;

namespace Jube.Test.Engine.Helpers.RespMessageQueueSerialization
{
    [Trait("Category", "Unit")]
    public sealed class RespMessageQueueSerializationTests
    {
        private static readonly string[] pooledMembers =
        [
            "dictionary", "ttlCounter", "sanction", "abstraction", "abstractionCalculation", "httpAdaptation",
            "exhaustiveAdaptation", "activation", "advancedAnalyticsAdaptation", "exhaustiveAdaptationDetail",
            "advancedAnalyticsAdaptationDetail", "graph", "svirfd"
        ];

        private static readonly string[] notQueued =
        [
            "EntityAnalysisModelInstanceEntryPayload.ArchiveJson",
            "EntityAnalysisModelInstanceEntryPayload.ResponseJson",
            "EntityAnalysisModelInstanceEntryPayload.ResponseBody",
            "EntityAnalysisModelInstanceEntryPayload.ResponseContentType",
            "EntityAnalysisModelInstanceEntryPayload.JObject",
            "EntityAnalysisModelInstanceEntryPayload.XmlDocument",
            "EntityAnalysisModelInstanceEntryPayload.GraphArchive",
            "EntityAnalysisModelInstanceEntryPayload.SvirfdArchive",
            "EntityAnalysisModelInstanceEntryPayload.ReprocessingArchiveBatch",
            "EntityAnalysisModelInstanceEntryPayload.ArchivedTransaction",
            "EntityAnalysisModelInstanceEntryPayload.AbstractionCoverage",
            "EntityAnalysisModelInstanceEntryPayload.PartialHistory",
            "GraphEntity.Beyond",
            "Adaptation.IsSuppressed"
        ];

        private static readonly Type[] queued =
        [
            typeof(EntityAnalysisModelInstanceEntryPayload), typeof(CreateCase), typeof(ActivationWatcher),
            typeof(Notification), typeof(Webhook), typeof(ActivationProcess), typeof(TagMessage),
            typeof(HoldLegMessage)
        ];

        private static T RoundTrip<T>(T value, bool compression = true)
        {
            var options = RespMessageQueueResolver.Options(compression);

            return MessagePackSerializer.Deserialize<T>(MessagePackSerializer.Serialize(value, options), options);
        }

        private static string ArchiveJson(EntityAnalysisModelInstanceEntryPayload payload)
        {
            return Encoding.UTF8.GetString(BuildJsonResponses.BuildFullJson(payload,
                new JsonSerializationHelper().ArchiveJsonSerializer));
        }

        private static string WithPooledMembersSorted(string json)
        {
            var root = JsonConvert.DeserializeObject<JObject>(json,
                new JsonSerializerSettings { DateParseHandling = DateParseHandling.None })!;

            foreach (var name in pooledMembers)
            {
                if (root[name] is JObject member)
                {
                    root[name] = new JObject(member.Properties().OrderBy(o => o.Name, StringComparer.Ordinal));
                }
            }

            return root.ToString(Formatting.None);
        }

        private static List<Type> Reachable()
        {
            var seen = new List<Type>();
            var pending = new Queue<Type>(queued);

            while (pending.Count > 0)
            {
                var type = pending.Dequeue();

                if (seen.Contains(type))
                {
                    continue;
                }

                seen.Add(type);

                foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
                {
                    if (property.GetCustomAttribute<IgnoreMemberAttribute>() == null)
                    {
                        Add(property.PropertyType);
                    }
                }
            }

            return seen;

            void Add(Type type)
            {
                while (type.IsArray)
                {
                    type = type.GetElementType()!;
                }

                if (type.IsGenericType)
                {
                    foreach (var argument in type.GetGenericArguments())
                    {
                        Add(argument);
                    }
                }

                if (type.Namespace?.StartsWith("Jube.", StringComparison.Ordinal) == true
                    && type.Assembly.GetName().Name != "Jube.Dictionary" && !type.IsEnum
                    && type.Assembly != typeof(IpResponse).Assembly)
                {
                    pending.Enqueue(type);
                }
            }
        }

        private static string Name(Type type)
        {
            return type.IsGenericType
                ? $"{type.Name.Split('`')[0]}<{string.Join(",", type.GetGenericArguments().Select(Name))}>"
                : type.Name;
        }

        [Fact]
        public void EveryReachableTypeAndPropertyIsDecorated()
        {
            var types = Reachable();
            var offenders = new List<string>();
            var ignored = new List<string>();

            types.Count.Should().BeGreaterThan(30, "the walk must reach the whole payload");

            foreach (var type in types)
            {
                if (type.GetCustomAttribute<MessagePackObjectAttribute>() == null)
                {
                    offenders.Add($"{Name(type)} has no MessagePackObject");
                }

                var keys = new List<int>();

                foreach (var property in type.GetProperties(BindingFlags.Instance | BindingFlags.Public))
                {
                    var key = property.GetCustomAttribute<KeyAttribute>();
                    var ignore = property.GetCustomAttribute<IgnoreMemberAttribute>() != null;

                    if (ignore)
                    {
                        ignored.Add($"{Name(type)}.{property.Name}");
                    }
                    else if (key?.IntKey == null)
                    {
                        offenders.Add($"{Name(type)}.{property.Name} has no Key");
                    }
                    else
                    {
                        keys.Add(key.IntKey.Value);
                    }
                }

                if (keys.Distinct().Count() != keys.Count)
                {
                    offenders.Add($"{Name(type)} repeats a key");
                }
            }

            offenders.Should().BeEmpty();
            ignored.Should().BeEquivalentTo(notQueued,
                "a member left out of the queue is lost to the archive, so every one is named here");
        }

        [Theory]
        [InlineData(typeof(EntityAnalysisModelInstanceEntryPayload),
            "Payload,ResponseElevation,EntityAnalysisModelInstanceName,R,CreatedDate,EntityAnalysisModelGuid,EntityAnalysisModelName,EntityAnalysisModelInstanceGuid,EntityAnalysisModelInstanceEntryGuid,EntityInstanceEntryId,ResponseElevationLimit,ReferenceDate,EntityAnalysisModelReprocessingRuleInstanceId,ArchiveEnqueueDate,MatchedGatewayRule,PrevailingEntityAnalysisModelActivationRuleId,PrevailingEntityAnalysisModelActivationRuleName,EntityAnalysisModelActivationRuleCount,Dictionary,TtlCounter,Sanction,Abstraction,AbstractionCalculation,HttpAdaptation,ExhaustiveAdaptation,Activation,SanctionMatch,ShadowActivation,ThresholdBreach,ThresholdBreached,CreateCase,Tag,Logs,InvokeTaskPerformance,ResponseTimePipeline,IsSampled,ImplicitAsyncTimedOut,AdvancedAnalyticsAdaptation,ExhaustiveAdaptationDetail,AdvancedAnalyticsAdaptationDetail,Hold,ResponseElevationOutcomeId,Graph,Svirfd,SvirfdArchiveNames,ArchiveKeys,EnableRdbmsArchive,EntityAnalysisModelId,TenantRegistryId,QueuedDate")]
        [InlineData(typeof(CreateCase),
            "TenantRegistryId,EntityAnalysisModelInstanceEntryGuid,CaseWorkflowGuid,CaseWorkflowStatusGuid,EntityAnalysisModelActivationRuleGuid,CaseKeyValue,CaseKey,SuspendBypass,SuspendBypassDate,Json")]
        [InlineData(typeof(Notification),
            "NotificationSubject,NotificationDestination,NotificationBody,NotificationTypeId,EntityAnalysisModelInstanceEntryGuid,TenantRegistryId,EntityAnalysisModelGuid")]
        [InlineData(typeof(Webhook),
            "Url,HttpEndpointTypeId,Body,HeaderName,SecretEnvironmentVariable,TenantRegistryId,EntityAnalysisModelInstanceEntryGuid,IdempotencyKey,EntityAnalysisModelGuid")]
        [InlineData(typeof(ActivationProcess),
            "TenantRegistryId,EntityAnalysisModelId,EntityAnalysisModelGuid,EntityAnalysisModelName,ActivationRuleId,ActivationRuleGuid,ActivationRuleName,ProcessDefinitionKey,EntityAnalysisModelInstanceEntryGuid,ResponseElevation,Forced,ReferenceDate")]
        [InlineData(typeof(TagMessage), "Tag,EntityAnalysisModelInstanceEntryGuid,UserName")]
        [InlineData(typeof(HoldLegMessage), "EntityAnalysisModelInstanceEntryGuid,Leg,EnqueuedDate,AttemptedDate")]
        public void TheKeysOfAQueuedTypeAreOnlyEverAppended(Type type, string members)
        {
            var actual = type.GetProperties(BindingFlags.Instance | BindingFlags.Public)
                .Select(s => (s.Name, Key: s.GetCustomAttribute<KeyAttribute>()?.IntKey))
                .Where(w => w.Key != null).OrderBy(o => o.Key).Select(s => (s.Key!.Value, s.Name)).ToList();
            var pinned = members.Split(',').Select((name, index) => (index, name)).ToList();

            actual.Take(pinned.Count).Should().Equal(pinned,
                "containers of two versions share a list, so a key is never renumbered or reused");
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void APayloadPopulatedInEveryMemberBuildsByteIdenticalArchiveJsonAfterTheRoundTrip(bool compression)
        {
            var payload = new QueuedPayloadBuilder(1).Build();
            var before = ArchiveJson(payload);

            var after = ArchiveJson(RoundTrip(payload, compression));

            before.Should().Contain("\"svirfd\":{").And.Contain("\"graph\":{").And.Contain("\"alpha\"")
                .And.Contain("\"logs\":{").And.Contain("\"hold\":{").And.Contain("\"sanctionMatch\"");
            after.Should().Be(before);
        }

        [Fact]
        public void AnEmptyPayloadBuildsByteIdenticalArchiveJsonAfterTheRoundTrip()
        {
            var payload = new EntityAnalysisModelInstanceEntryPayload
            {
                ResponseElevation = null, ThresholdBreached = null
            };
            var before = ArchiveJson(payload);

            var restored = RoundTrip(payload);

            ArchiveJson(restored).Should().Be(before);
            restored.Payload.Should().BeNull();
            restored.Dictionary.Should().BeNull();
            restored.ArchiveKeys.Should().BeNull();
            restored.CreateCase.Should().BeNull();
            restored.ResponseElevation.Should().BeNull();
            restored.Svirfd.Should().BeNull();
        }

        [Fact]
        public void SeveralEntriesInEveryDictionaryKeepEveryValueAlthoughAPooledDictionaryHasItsOwnOrder()
        {
            var payload = new QueuedPayloadBuilder(6).Build();
            var before = ArchiveJson(payload);

            var after = ArchiveJson(RoundTrip(payload));

            WithPooledMembersSorted(after).Should().Be(WithPooledMembersSorted(before));
        }

        [Fact]
        public void EveryQueuedMemberComesBackIncludingThoseTheArchiveJsonLeavesOut()
        {
            var payload = new QueuedPayloadBuilder(3).Build();

            var restored = RoundTrip(payload);

            restored.Should().BeEquivalentTo(payload, options => options
                .RespectingRuntimeTypes()
                .Excluding(e => e.Payload)
                .Excluding(e => e.JObject)
                .Excluding(e => e.XmlDocument)
                .Excluding(e => e.SvirfdArchive));
            restored.ThresholdBreached.Should().Equal(payload.ThresholdBreached);
            restored.SvirfdArchiveNames.Should().Equal(payload.SvirfdArchiveNames);
            restored.TenantRegistryId.Should().Be(payload.TenantRegistryId).And.NotBe(0);
            restored.EntityAnalysisModelId.Should().Be(payload.EntityAnalysisModelId).And.NotBe(0);
            restored.EnableRdbmsArchive.Should().BeTrue();
            restored.QueuedDate.Should().Be(payload.QueuedDate);
            restored.CreateCase.Json.Should().Be(payload.CreateCase.Json).And.NotBeNull();
            restored.CreateCase.TenantRegistryId.Should().Be(payload.CreateCase.TenantRegistryId).And.NotBe(0);
            restored.ArchiveKeys.Should().HaveCount(2).And.BeEquivalentTo(payload.ArchiveKeys,
                options => options.WithStrictOrdering());
        }

        [Fact]
        public void ThePayloadDictionaryKeepsItsOrderAndTheStoredTypeOfEveryValue()
        {
            var payload = new QueuedPayloadBuilder(1).Build();

            var restored = RoundTrip(payload).Payload;

            restored.Select(s => (s.Key, s.Value.Type, s.Value.ToString())).Should()
                .Equal(payload.Payload.Select(s => (s.Key, s.Value.Type, s.Value.ToString())));
        }

        [Fact]
        public void AnEmptyPayloadDictionaryComesBackAbleToGrow()
        {
            var restored = RoundTrip(new EntityAnalysisModelInstanceEntryPayload
            {
                Payload = new DictionaryNoBoxing<string>(8)
            }).Payload;

            restored.Count.Should().Be(0);
            restored.Add("later", 1);
            restored.Count.Should().Be(1);
        }

        [Theory]
        [InlineData(DateTimeKind.Utc)]
        [InlineData(DateTimeKind.Unspecified)]
        [InlineData(DateTimeKind.Local)]
        public void TheKindAndTicksOfADateSurvive(DateTimeKind kind)
        {
            var date = new DateTime(2026, 6, 7, 8, 9, 10, kind).AddTicks(1234);
            var restored = RoundTrip(new EntityAnalysisModelInstanceEntryPayload
            {
                CreatedDate = date, ReferenceDate = date,
                ResponseTimePipeline = new ResponseTimePipeline()
            });

            restored.CreatedDate.Kind.Should().Be(kind);
            restored.CreatedDate.Ticks.Should().Be(date.Ticks);
            restored.ReferenceDate.Kind.Should().Be(kind);
        }

        [Fact]
        public void TheSmallMessagesComeBackEqual()
        {
            var builder = new QueuedPayloadBuilder(1);

            Same<CreateCase>();
            Same<ActivationWatcher>();
            Same<Notification>();
            Same<Webhook>();
            Same<ActivationProcess>();
            Same<TagMessage>();

            return;

            void Same<T>()
            {
                var message = builder.Populate<T>();

                RoundTrip(message).Should().BeEquivalentTo(message, options => options.RespectingRuntimeTypes());
            }
        }

        [Fact]
        public void AnAppendedKeyReadsOldBytesAndAnOldReaderReadsNewBytes()
        {
            var options = RespMessageQueueResolver.Options(true);

            var fromOld = MessagePackSerializer.Deserialize<QueuedTypeVersionTwo>(
                MessagePackSerializer.Serialize(new QueuedTypeVersionOne { Number = 1, Text = "old" }, options),
                options);
            var fromNew = MessagePackSerializer.Deserialize<QueuedTypeVersionOne>(
                MessagePackSerializer.Serialize(
                    new QueuedTypeVersionTwo { Number = 2, Text = "new", Appended = "extra" }, options), options);

            fromOld.Should().BeEquivalentTo(new { Number = 1, Text = "old", Appended = null as string });
            fromNew.Should().BeEquivalentTo(new { Number = 2, Text = "new" });
        }

        [Fact]
        public void AMessageThatIsNotAPayloadFailsAsASerialisationError()
        {
            byte[] garbage = [0xc1, 0xc1];

            var act = () => MessagePackSerializer.Deserialize<EntityAnalysisModelInstanceEntryPayload>(garbage,
                RespMessageQueueResolver.Options(true));

            act.Should().Throw<MessagePackSerializationException>();
        }

        [Fact]
        public void TheMembersTheArchiveReadsDespiteBeingLeftOutOfItsJsonAreQueued()
        {
            typeof(EntityAnalysisModelInstanceEntryPayload).GetProperties()
                .Where(w => w.GetCustomAttribute<JsonIgnoreAttribute>() != null
                            && w.GetCustomAttribute<KeyAttribute>() != null)
                .Select(s => s.Name).Should().BeEquivalentTo("ThresholdBreached", "Graph", "Svirfd",
                    "SvirfdArchiveNames", "ArchiveKeys", "EnableRdbmsArchive", "EntityAnalysisModelId",
                    "TenantRegistryId", "QueuedDate");
        }
    }
}