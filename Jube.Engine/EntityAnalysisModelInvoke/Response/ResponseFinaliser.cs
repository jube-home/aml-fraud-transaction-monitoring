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
    using Jube.Dto.Options;
    using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

    public static class ResponseFinaliser
    {
        public static bool IsXml(Context context)
        {
            return context.EntityAnalysisModel.Flags.PayloadFormat == PayloadFormat.Xml;
        }

        public static string DefaultContentType(Context context)
        {
            return IsXml(context) ? ResponseTranscoder.XmlContentType : ResponseTranscoder.JsonContentType;
        }

        public static byte[] ToWire(Context context, byte[] platformJson)
        {
            return IsXml(context) ? ResponseTranscoder.JsonToXml(platformJson) : platformJson;
        }

        public static void Apply(Context context)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            var platformJson = payload.ResponseJson is { Length: > 0 }
                ? payload.ResponseJson
                : payload.ArchiveJson;

            payload.ResponseBody = ToWire(context, platformJson);
            payload.ResponseContentType = DefaultContentType(context);
        }

        public static System.Threading.Tasks.Task ApplyAsync(Context context)
        {
            Apply(context);

            return ResponseScriptRunner.RunAsync(context);
        }

        public static (byte[] Body, string ContentType) Resolve(Context context)
        {
            if (context.ImplicitAsyncTimedOut)
            {
                return (
                    context.ImplicitAsyncTimeoutResponseBody ??
                    ToWire(context, context.ImplicitAsyncTimeoutResponseJson),
                    DefaultContentType(context));
            }

            return ResolveCompleted(context);
        }

        public static (byte[] Body, string ContentType) ResolveCompleted(Context context)
        {
            var payload = context.EntityAnalysisModelInstanceEntryPayload;

            if (payload.ResponseBody is { Length: > 0 })
            {
                return (payload.ResponseBody, payload.ResponseContentType ?? DefaultContentType(context));
            }

            Apply(context);

            return (payload.ResponseBody, payload.ResponseContentType);
        }
    }
}