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
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.InteropServices;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Sandbox.Harness.Models;
using log4net;

namespace Jube.Sandbox.Harness
{
    public static class ExampleCompiler
    {
        public static List<CompiledExample> CompileAll(ILog log)
        {
            var root = Path.Combine(AppContext.BaseDirectory, "Examples");
            var references = References();

            return
            [
                .. Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories)
                    .OrderBy(f => f, StringComparer.CurrentCulture)
                    .Select((file, index) =>
                    {
                        var script = new EntityAnalysisModelInlineScript
                        {
                            Id = index + 1,
                            Name = Path.GetFileNameWithoutExtension(file),
                            InlineScriptCode = File.ReadAllText(file),
                            LanguageId = 2
                        };

                        var compile = script.CompileAndConfigure(references, log);

                        var errors = compile.Errors != null
                            ? [compile.ErrorsSummary]
                            : script.InlineScriptType == null
                                ? [InlineScriptCompilationExtensions.NoImplementation]
                                : script.HookErrors;

                        return new CompiledExample(Path.GetRelativePath(root, file), script, errors);
                    })
            ];
        }

        private static string[] References()
        {
            var loaded = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location))
                .Select(a => a.Location);

            var onDisk = new[] { AppContext.BaseDirectory, RuntimeEnvironment.GetRuntimeDirectory() }
                .SelectMany(directory => Directory.GetFiles(directory, "*.dll"))
                .Where(IsManaged);

            return
            [
                .. loaded.Concat(onDisk)
                    .GroupBy(Path.GetFileName, StringComparer.OrdinalIgnoreCase)
                    .Select(g => g.First())
            ];
        }

        private static bool IsManaged(string path)
        {
            try
            {
                AssemblyName.GetAssemblyName(path);

                return true;
            }
            catch (Exception ex) when (ex is BadImageFormatException or FileLoadException)
            {
                return false;
            }
        }
    }
}