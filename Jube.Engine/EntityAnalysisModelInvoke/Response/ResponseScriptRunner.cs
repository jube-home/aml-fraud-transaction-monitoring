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

namespace Jube.Engine.EntityAnalysisModelInvoke.Response
{
    using System;
    using System.IO;
    using System.Linq;
    using System.Net.Http.Headers;
    using System.Text;
    using System.Threading.Tasks;
    using Context.Extensions;
    using EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;
    using EngineInlineScript =
        EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript.
        EntityAnalysisModelInlineScript;

    public static class ResponseScriptRunner
    {
        public const int MaximumBodyBytes = 8 * 1024 * 1024;
        public const int DefaultTimeoutMilliseconds = 2000;

        public static EngineInlineScript Select(Context context)
        {
            var scripts = context.Snapshot?.EntityAnalysisModelInlineScripts?
                .Where(s => s.EntityAnalysisModelInlineScriptEvents.Any(IsResponseEvent))
                .OrderBy(s => s.Id)
                .ToList();

            if (scripts == null || scripts.Count == 0)
            {
                return null;
            }

            if (scripts.Count > 1)
            {
                context.Log?.Warn(
                    $"Entity Invoke: model {context.EntityAnalysisModel?.Instance.Id} has {scripts.Count} Response Inline Scripts; only the first, Id {scripts[0].Id}, is used.");
            }

            return scripts[0];
        }

        public static bool TryAccept(byte[] body, string contentType, string defaultContentType, out string accepted,
            out string reason)
        {
            accepted = null;
            reason = null;

            if (body == null || body.Length == 0)
            {
                reason = "the script set no body";

                return false;
            }

            if (body.Length > MaximumBodyBytes)
            {
                reason = $"the body is {body.Length} bytes, over the limit of {MaximumBodyBytes}";

                return false;
            }

            if (string.IsNullOrWhiteSpace(contentType))
            {
                accepted = defaultContentType;

                return true;
            }

            if (contentType.Any(char.IsControl) || !MediaTypeHeaderValue.TryParse(contentType, out _))
            {
                reason = "the content type is not a valid media type";

                return false;
            }

            accepted = contentType;

            return true;
        }

        public static async Task RunAsync(Context context)
        {
            var script = Select(context);

            if (script == null)
            {
                return;
            }

            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            try
            {
                var platformJson = payload.ResponseJson is { Length: > 0 }
                    ? payload.ResponseJson
                    : payload.ArchiveJson;

                if (platformJson is { Length: > 0 })
                {
                    // ReSharper disable once UseAwaitUsing
                    using var reader =
                        new JsonTextReader(new StreamReader(new MemoryStream(platformJson), Encoding.UTF8));
                    reader.DateParseHandling = DateParseHandling.None;

                    context.ResponseJObject = await JObject.LoadAsync(reader).ConfigureAwait(false);
                }

                context.TraceLog($"is going to invoke Response Inline Script {script.Name}.");

                var timeout = TimeSpan.FromMilliseconds(Timeout(context));
                var instance = script.ActivatorDelegate();

                var succeeded = await Task.Run(() => script.ExecuteAsyncDelegate(instance, context))
                    .WaitAsync(timeout, context.TimeProvider).ConfigureAwait(false);

                if (!succeeded)
                {
                    context.TraceLog(
                        $"has had Response Inline Script {script.Name} return false, so the platform response is sent.");

                    return;
                }

                if (!TryAccept(context.ScriptedResponseBody, context.ScriptedResponseContentType,
                        ResponseFinaliser.DefaultContentType(context), out var contentType, out var reason))
                {
                    context.Log.Error(
                        $"Entity Invoke: GUID {payload.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel.Instance.Id}: Response Inline Script {script.Id} was not used because {reason}; the platform response is sent.");

                    return;
                }

                payload.ResponseBody = context.ScriptedResponseBody;
                payload.ResponseContentType = contentType;

                context.TraceLog($"has used the response of Response Inline Script {script.Name}.");
            }
            catch (TimeoutException)
            {
                context.Log.Error(
                    $"Entity Invoke: GUID {payload.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel.Instance.Id}: Response Inline Script {script.Id} timed out after {Timeout(context)} milliseconds; the platform response is sent.");
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                context.Log.Error(
                    $"Entity Invoke: GUID {payload.EntityAnalysisModelInstanceEntryGuid} and model {context.EntityAnalysisModel.Instance.Id}: Response Inline Script {script.Id} has produced an error {ex}; the platform response is sent.");
            }
            finally
            {
                context.ResponseJObject = null;
            }
        }

        private static bool IsResponseEvent(EntityAnalysisModelInlineScriptEvent e)
        {
            return e.EntityAnalysisModelInlineScriptEventType == EntityAnalysisModelInlineScriptEventTypeEnum.Response;
        }

        private static int Timeout(Context context)
        {
            return context.Environment != null &&
                   int.TryParse(context.Environment.AppSettings("ResponseScriptTimeoutMilliseconds"), out var value) &&
                   value > 0
                ? value
                : DefaultTimeoutMilliseconds;
        }
    }
}