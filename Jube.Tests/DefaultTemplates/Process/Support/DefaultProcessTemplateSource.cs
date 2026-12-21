/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using System.Security.Cryptography;
using System.Text;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Library.Models;
using Jube.Service.Process.Tools;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Process.Abstractions.Models;

namespace Jube.Test.DefaultTemplates.Process.Support
{
    internal static class DefaultProcessTemplateSource
    {
        public const string CaptureVariable = "JubeProcessTemplateCapture";

        private static readonly ProcessDefinitionGuard guard = new(tools: ProcessToolRegistry.Default);

        public static int GuardVersion => guard.Version;

        public static Guid TemplateGuid(byte kindId, string key)
        {
            var hash = MD5.HashData(Encoding.UTF8.GetBytes($"jube-default:DefaultProcessDefinition:{kindId}/{key}"));

            return new Guid(Convert.ToHexString(hash));
        }

        public static IReadOnlyList<DefaultProcessTemplateRow> Rows()
        {
            return [.. ProcessLibrary.Definitions.Select(Row)];
        }

        private static DefaultProcessTemplateRow Row(ProcessLibraryDefinition library, int index)
        {
            var inspected = guard.Inspect(new ProcessDefinitionSubmission(0, library.Kind, library.Name,
                Encoding.UTF8.GetBytes(library.Xml)));

            if (!inspected.IsAccepted || inspected.Definition is null)
            {
                throw new InvalidOperationException(
                    $"The library definition '{library.Key}' does not pass the deployment guard.");
            }

            var guarded = inspected.Definition;
            var kind = (byte)library.Kind;

            return new DefaultProcessTemplateRow(TemplateGuid(kind, library.Key), library.Key, kind,
                (short?)library.ProcessTypeId, library.Name, library.Description, library.Xml, guarded.ContentHash,
                guarded.GuardVersion, guarded.HistoryTimeToLiveDays, ProcessDefinitionMapper.ToJson(guarded.Topics),
                ProcessDefinitionMapper.ToJson(guarded.CalledDefinitionKeys),
                ProcessDefinitionMapper.ToJson(guarded.DecisionKeys), library.RunAsUser, index + 1);
        }
    }
}