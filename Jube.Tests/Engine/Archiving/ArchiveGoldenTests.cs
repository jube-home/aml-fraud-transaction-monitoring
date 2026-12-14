using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Npgsql;
using Xunit;

namespace Jube.Test.Engine.Archiving
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ArchiveGoldenTests(ArchiveGoldenModelScaffoldFixture fixture)
        : IClassFixture<ArchiveGoldenModelScaffoldFixture>
    {
        private const string CaptureVariable = "JubeArchiveGoldenCapture";
        private const string Masked = "*";

        private static readonly HashSet<string> volatileMembers = new(StringComparer.OrdinalIgnoreCase)
        {
            "entityAnalysisModelGuid", "entityAnalysisModelName", "entityAnalysisModelInstanceGuid",
            "entityAnalysisModelInstanceName", "entityAnalysisModelInstanceEntryGuid", "createdDate",
            "invokeTaskPerformance", "responseTimePipeline", "logs", "otp", "content", "caseWorkflowGuid",
            "caseWorkflowStatusGuid", "entityAnalysisModelActivationRuleGuid", "suspendBypassDate",
            "prevailingEntityAnalysisModelActivationRuleId", "prevailingEntityAnalysisModelActivationRuleName"
        };

        private static string GoldenPath([CallerFilePath] string source = "")
        {
            return Path.Combine(Path.GetDirectoryName(source)!, "Golden", "archive-golden.json");
        }

        [Fact]
        public async Task TheArchivedRowsAndResponsesAreWhatTheyWereBeforeTheQueueAsync()
        {
            var scaffold = await fixture.CreateIsolatedAsync();
            var result = new JArray();

            for (var i = 1; i <= 3; i++)
            {
                var payload = Payloads.Example()
                    .With("TxnId", $"golden-{i}")
                    .With("AccountId", "golden-account")
                    .With("CurrencyAmount", $"{i * 100}.5");

                var response = await fixture.Api.InvokeAsync(scaffold, payload);
                response.Status.Should().Be(200, response.Body);

                var guid = Guid.Parse(response.String("entityAnalysisModelInstanceEntryGuid")
                                      ?? response.String("EntityAnalysisModelInstanceEntryGuid")!);

                var row = await ArchiveRowAsync(guid);
                row["response"] = Mask(Parse(response.Body));
                result.Add(row);
            }

            var actual = result.ToString(Formatting.Indented).Replace("\r\n", "\n");

            if (Environment.GetEnvironmentVariable(CaptureVariable) is { Length: > 0 } capture)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(capture)!);
                await File.WriteAllTextAsync(capture, actual, new UTF8Encoding(false));

                return;
            }

            actual.Should().Be((await File.ReadAllTextAsync(GoldenPath())).Replace("\r\n", "\n"));
        }

        private static JToken Parse(string json)
        {
            using var reader = new JsonTextReader(new StringReader(json));
            reader.DateParseHandling = DateParseHandling.None;
            reader.FloatParseHandling = FloatParseHandling.Decimal;

            return JToken.ReadFrom(reader);
        }

        private static JToken Mask(JToken token)
        {
            switch (token)
            {
                case JObject jObject:
                {
                    var sorted = jObject.Properties().OrderBy(p => p.Name, StringComparer.Ordinal).ToList();
                    jObject.RemoveAll();

                    foreach (var property in sorted)
                    {
                        jObject.Add(property);

                        if (volatileMembers.Contains(property.Name))
                        {
                            property.Value = Masked;
                        }
                        else
                        {
                            Mask(property.Value);
                        }
                    }

                    break;
                }
                case JArray array:
                {
                    foreach (var item in array)
                    {
                        Mask(item);
                    }

                    break;
                }
            }

            return token;
        }

        private static async Task<JObject> ArchiveRowAsync(Guid guid)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);

            var deadline = DateTime.UtcNow.AddSeconds(60);

            while (true)
            {
                await using var command = new NpgsqlCommand(
                    "SELECT \"Json\"::text, \"EntryKeyValue\", \"ResponseElevation\", \"ActivationRuleCount\", " +
                    "\"ResponseElevationOutcomeId\", \"Version\", " +
                    "to_char(\"ReferenceDate\", 'YYYY-MM-DD\"T\"HH24:MI:SS.US'), " +
                    "(SELECT string_agg(concat_ws('|', k.\"ProcessingTypeId\", k.\"Key\", k.\"KeyValueString\", " +
                    "k.\"KeyValueInteger\", k.\"KeyValueFloat\", k.\"KeyValueBoolean\", k.\"KeyValueDate\"), E'\\n' " +
                    "ORDER BY k.\"ProcessingTypeId\", k.\"Key\") FROM \"ArchiveKey\" k " +
                    "WHERE k.\"EntityAnalysisModelInstanceEntryGuid\" = a.\"EntityAnalysisModelInstanceEntryGuid\") " +
                    "FROM \"Archive\" a WHERE \"EntityAnalysisModelInstanceEntryGuid\" = @guid", connection);
                command.Parameters.AddWithValue("guid", guid);

                await using (var reader = await command.ExecuteReaderAsync())
                {
                    if (await reader.ReadAsync() && !await reader.IsDBNullAsync(7))
                    {
                        return new JObject
                        {
                            ["json"] = Mask(Parse(reader.GetString(0))),
                            ["entryKeyValue"] = reader.GetString(1),
                            ["responseElevation"] = reader.GetDouble(2),
                            ["activationRuleCount"] = reader.GetInt32(3),
                            ["responseElevationOutcomeId"] = reader.GetInt16(4),
                            ["version"] = reader.GetInt32(5),
                            ["referenceDate"] = reader.GetString(6),
                            ["keys"] = new JArray([.. reader.GetString(7).Split('\n').Cast<object>()])
                        };
                    }
                }

                DateTime.UtcNow.Should().BeBefore(deadline, "the transaction is archived");
                await Task.Delay(100);
            }
        }
    }
}