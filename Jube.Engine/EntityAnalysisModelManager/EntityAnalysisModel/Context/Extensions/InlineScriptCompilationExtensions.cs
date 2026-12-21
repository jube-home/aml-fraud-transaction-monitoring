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
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading.Tasks;
using Jube.Data.Repository.Models;
using Jube.Engine.Attributes.Events;
using Jube.Engine.Attributes.Properties;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models.EntityAnalysisModelInlineScript.
    EntityAnalysisModelInlineScriptPropertyAttribute;
using Jube.Engine.EntityAnalysisModelManager.Helpers;
using Jube.Engine.InlineScriptEvents;
using Jube.Engine.Interfaces;
using Jube.Engine.Models;
using Jube.Parser.Compiler;
using log4net;

namespace Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Context.Extensions
{
    public static class InlineScriptCompilationExtensions
    {
        private static readonly string[] xmlFrameworkFiles =
        [
            "System.Private.Xml.dll", "System.Xml.XmlDocument.dll", "System.Xml.ReaderWriter.dll",
            "System.Xml.XPath.dll", "System.Xml.XPath.XmlDocument.dll", "System.Private.Xml.Linq.dll",
            "System.Xml.Linq.dll"
        ];

        public const string NoImplementation = "No public class implementing IInlineScript was found.";

        public static string[] BuildDependencyArray(string binaryPath, string frameworkPath, string dependencies)
        {
            var baseArray = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location) &&
                            a.GetName().Name?.EndsWith(".resources", StringComparison.Ordinal) != true)
                .Select(a => a.Location)
                .ToArray();

            var alwaysInclude = new[]
                {
                    ResolveDependencyPath(binaryPath, frameworkPath, "Jube.Cryptography.dll")
                }
                .Concat(xmlFrameworkFiles
                    .Select(file => Path.Combine(frameworkPath, file))
                    .Where(File.Exists))
                .Where(path => !baseArray.Contains(path, StringComparer.OrdinalIgnoreCase))
                .ToArray();

            if (string.IsNullOrWhiteSpace(dependencies))
            {
                return [.. baseArray, .. alwaysInclude];
            }

            var additionalDeps = dependencies
                .Split([';', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Select(file => ResolveDependencyPath(binaryPath, frameworkPath, file))
                .ToArray();

            return [.. baseArray, .. alwaysInclude, .. additionalDeps];
        }

        private static string ResolveDependencyPath(string binaryPath, string frameworkPath, string file)
        {
            var path = Path.Combine(binaryPath, file);

            return File.Exists(path)
                ? path
                : Path.Combine(frameworkPath, file);
        }

        extension(EntityAnalysisModelInlineScript inlineScript)
        {
            public Compile CompileAndConfigure(
                string[] dependencyArray, ILog log)
            {
                var compile = new Compile();

                compile.CompileCode(inlineScript.InlineScriptCode, log, dependencyArray,
                    inlineScript.LanguageId == 2 ? Compile.Language.CSharp : Compile.Language.Vb);

                if (compile.Errors != null)
                {
                    return compile;
                }

                inlineScript.ConfigureFromAssembly(compile.CompiledAssembly);

                return compile;
            }

            public void ConfigureFromAssembly(Assembly assembly)
            {
                inlineScript.InlineScriptCompile = assembly;
                inlineScript.ClassName = null;
                inlineScript.InlineScriptType = null;

                var interfaceType = typeof(IInlineScript);

                var implementations = inlineScript.InlineScriptCompile.GetExportedTypes()
                    .Where(t => interfaceType.IsAssignableFrom(t) && t.IsClass && !t.IsAbstract);

                foreach (var type in implementations)
                {
                    inlineScript.ClassName = type.FullName;
                    break;
                }

                if (inlineScript.ClassName != null)
                {
                    inlineScript.InlineScriptType = inlineScript.InlineScriptCompile.GetType(inlineScript.ClassName);
                }

                if (inlineScript.InlineScriptType == null)
                {
                    return;
                }

                SetupInlineScriptDelegates(inlineScript);
                SetupEvents(inlineScript);
                SetupHooks(inlineScript);
                SetupPropertyAttributes(inlineScript);
            }

            public bool HasChanged(string code,
                string dependencies, byte languageId)
            {
                return !string.Equals(inlineScript.InlineScriptCode, code, StringComparison.Ordinal)
                       || !string.Equals(inlineScript.Dependencies ?? string.Empty, dependencies ?? string.Empty,
                           StringComparison.Ordinal)
                       || inlineScript.LanguageId != languageId;
            }
        }

        public static InlineScriptLoadResult Load(List<EntityAnalysisModelInlineScript> inlineScripts,
            ConcurrentDictionary<string, Assembly> hashCacheAssembly,
            ConcurrentDictionary<string, HashCacheAssemblyPayload> hashCacheAssemblyMetadata,
            Data.Poco.EntityAnalysisInlineScript record, string binaryPath, string frameworkPath, ILog log)
        {
            var languageId = record.LanguageId ?? 1;
            var index = inlineScripts.FindIndex(x => x.Id == record.Id);

            if (index >= 0 && !inlineScripts[index].HasChanged(record.Code, record.Dependency, languageId))
            {
                inlineScripts[index].Name = record.Name;
                inlineScripts[index].CreatedDate = record.CreatedDate;

                return new InlineScriptLoadResult(false, true, null);
            }

            var inlineScript = new EntityAnalysisModelInlineScript
            {
                Id = record.Id,
                Name = record.Name,
                CreatedDate = record.CreatedDate,
                InlineScriptCode = record.Code,
                Dependencies = record.Dependency,
                LanguageId = languageId
            };

            var hash = HashHelper.GetHash(inlineScript.InlineScriptCode);

            if (hashCacheAssembly.TryGetValue(hash, out var assembly))
            {
                inlineScript.ConfigureFromAssembly(assembly);
            }
            else
            {
                var compile = inlineScript.CompileAndConfigure(
                    BuildDependencyArray(binaryPath, frameworkPath, inlineScript.Dependencies), log);

                if (compile.Errors != null)
                {
                    foreach (var error in compile.Errors)
                    {
                        log.Error(
                            $"Entity Start: Could not compile inline script: {inlineScript.Id} with error: {error}.");
                    }

                    return new InlineScriptLoadResult(true, false, compile.ErrorsSummary);
                }

                hashCacheAssembly.TryAdd(hash, compile.CompiledAssembly);
                hashCacheAssemblyMetadata.TryAdd(hash,
                    new HashCacheAssemblyPayload(compile.CompiledAssemblyBytes, compile.CompiledAssemblyBinary,
                        inlineScript.InlineScriptCode));
            }

            if (inlineScript.InlineScriptType == null)
            {
                log.Error(
                    $"Entity Start: Could not load inline script: {inlineScript.Id} as it has no public class implementing IInlineScript.");

                return new InlineScriptLoadResult(true, false, NoImplementation);
            }

            if (inlineScript.HookErrors.Count > 0)
            {
                var hookErrors = string.Join(" ", inlineScript.HookErrors);

                log.Error(
                    $"Entity Start: Could not load inline script: {inlineScript.Id} as its event methods are not valid: {hookErrors}");

                return new InlineScriptLoadResult(true, false, hookErrors);
            }

            if (index >= 0)
            {
                inlineScripts[index] = inlineScript;
            }
            else
            {
                inlineScripts.Add(inlineScript);
            }

            return new InlineScriptLoadResult(true, true, null);
        }

        private static void SetupPropertyAttributes(EntityAnalysisModelInlineScript inlineScript)
        {
            inlineScript.EntityAnalysisModelInlineScriptPropertyAttributes.Clear();
            inlineScript.GroupingKeys.Clear();

            foreach (var p in inlineScript.InlineScriptType.GetProperties(BindingFlags.Instance | BindingFlags.Public))
            {
                var entityAnalysisModelInlineScriptProperty = new EntityAnalysisModelInlineScriptPropertyAttribute
                {
                    Name = p.Name,
                    ReportTable = p.GetCustomAttribute<ReportTable>() != null,
                    Latitude = p.GetCustomAttribute<Latitude>() != null,
                    Longitude = p.GetCustomAttribute<Longitude>() != null,
                    ResponsePayload = p.GetCustomAttribute<ResponsePayload>() != null,
                    CacheIndexId = p.GetCustomAttribute<CacheIndex>()?.Id,
                    GetValueDelegate = CompileGetValueDelegate(p),
                    PropertyType = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType
                };

                var searchKeyAttribute = p.GetCustomAttribute<SearchKey>();

                if (searchKeyAttribute != null)
                {
                    var distinctSearchKey = new DistinctSearchKey
                    {
                        SearchKey = p.Name,
                        SearchKeyTtlInterval = searchKeyAttribute.SearchKeyTtlInterval,
                        SearchKeyTtlIntervalValue = searchKeyAttribute.SearchKeyTtlIntervalValue,
                        SearchKeyFetchLimit = searchKeyAttribute.SearchKeyFetchLimit,
                        SearchKeyCache = searchKeyAttribute.SearchKeyCache,
                        SearchKeyCacheInterval = searchKeyAttribute.SearchKeyCacheInterval,
                        SearchKeyCacheValue = searchKeyAttribute.SearchKeyCacheValue,
                        SearchKeyCacheSample = searchKeyAttribute.SearchKeyCacheSample,
                        SearchKeyCacheFetchLimit = searchKeyAttribute.SearchKeyCacheFetchLimit,
                        SearchKeyCacheTtlInterval = searchKeyAttribute.SearchKeyCacheTtlInterval,
                        SearchKeyCacheTtlValue = searchKeyAttribute.SearchKeyCacheTtlValue
                    };

                    inlineScript.GroupingKeys.Add(distinctSearchKey);
                    entityAnalysisModelInlineScriptProperty.SearchKey = distinctSearchKey;
                }

                inlineScript.EntityAnalysisModelInlineScriptPropertyAttributes.Add(p.Name,
                    entityAnalysisModelInlineScriptProperty);
            }
        }

        private static void SetupEvents(EntityAnalysisModelInlineScript inlineScript)
        {
            var shadowEntityAnalysisModelInlineScriptEventsToBeSorted =
                new List<EntityAnalysisModelInlineScriptEvent>();

            foreach (var attribute in inlineScript.PreProcessingMethodInfo.GetCustomAttributes())
            {
                var entityAnalysisModelInlineScriptEvent = new EntityAnalysisModelInlineScriptEvent();

                switch (attribute)
                {
                    case ActivationRuleOverrideEvent activationRuleOverrideEvent:
                        entityAnalysisModelInlineScriptEvent.EntityAnalysisModelInlineScriptEventType =
                            EntityAnalysisModelInlineScriptEventTypeEnum.AbstractionRuleOverride;

                        if (activationRuleOverrideEvent.Guid != null)
                        {
                            entityAnalysisModelInlineScriptEvent.Guid = Guid.Parse(activationRuleOverrideEvent.Guid);
                        }

                        entityAnalysisModelInlineScriptEvent.Priority = activationRuleOverrideEvent.Priority;
                        entityAnalysisModelInlineScriptEvent.Name = activationRuleOverrideEvent.Name;

                        shadowEntityAnalysisModelInlineScriptEventsToBeSorted.Add(entityAnalysisModelInlineScriptEvent);
                        break;

                    case ResponseEvent responseEvent:
                        entityAnalysisModelInlineScriptEvent.EntityAnalysisModelInlineScriptEventType =
                            EntityAnalysisModelInlineScriptEventTypeEnum.Response;

                        if (responseEvent.Guid != null)
                        {
                            entityAnalysisModelInlineScriptEvent.Guid = Guid.Parse(responseEvent.Guid);
                        }

                        entityAnalysisModelInlineScriptEvent.Priority = responseEvent.Priority;
                        entityAnalysisModelInlineScriptEvent.Name = responseEvent.Name;

                        shadowEntityAnalysisModelInlineScriptEventsToBeSorted.Add(entityAnalysisModelInlineScriptEvent);
                        break;

                    case PayloadEvent payloadEvent:
                        entityAnalysisModelInlineScriptEvent.EntityAnalysisModelInlineScriptEventType =
                            EntityAnalysisModelInlineScriptEventTypeEnum.Payload;

                        if (payloadEvent.Guid != null)
                        {
                            entityAnalysisModelInlineScriptEvent.Guid = Guid.Parse(payloadEvent.Guid);
                        }

                        entityAnalysisModelInlineScriptEvent.Priority = payloadEvent.Priority;
                        entityAnalysisModelInlineScriptEvent.Name = payloadEvent.Name;

                        shadowEntityAnalysisModelInlineScriptEventsToBeSorted.Add(entityAnalysisModelInlineScriptEvent);
                        break;
                }
            }

            inlineScript.EntityAnalysisModelInlineScriptEvents =
                [.. shadowEntityAnalysisModelInlineScriptEventsToBeSorted.OrderBy(o => o.Priority)];
        }

        private static void SetupHooks(EntityAnalysisModelInlineScript inlineScript)
        {
            var hooks = new List<InlineScriptHook>();
            var errors = new List<string>();

            foreach (var method in inlineScript.InlineScriptType.GetMethods(BindingFlags.Instance |
                                                                            BindingFlags.Public))
            {
                foreach (var attribute in method.GetCustomAttributes<InlineScriptEventAttribute>())
                {
                    var hook = CreateHook(inlineScript, method, attribute, out var error);

                    if (hook == null)
                    {
                        errors.Add(error);
                    }
                    else
                    {
                        hooks.Add(hook);
                    }
                }
            }

            inlineScript.Hooks = hooks;
            inlineScript.HookErrors = errors;
        }

        private static InlineScriptHook CreateHook(EntityAnalysisModelInlineScript inlineScript, MethodInfo method,
            InlineScriptEventAttribute attribute, out string error)
        {
            error = null;

            var descriptor = InlineScriptEventCatalogue.Of(attribute.Kind);
            var parameters = method.GetParameters();
            var contextType = typeof(EntityAnalysisModelInvoke.Context.Context);

            var signatureValid = method.ReturnType == typeof(Task<bool>)
                                 && parameters.Length is 1 or 2
                                 && parameters[0].ParameterType == contextType
                                 && (parameters.Length == 1 ||
                                     parameters[1].ParameterType.IsAssignableFrom(descriptor.ArgumentType));

            if (!signatureValid)
            {
                error =
                    $"Method {method.Name} decorated with {attribute.GetType().Name} must return Task<bool> and take a Context, optionally followed by {DescribeType(descriptor.ArgumentType)}.";

                return null;
            }

            switch (attribute)
            {
                case StageEvent { Stage: InvokeStage.Parse, Phase: EventPhase.Before }:
                    error =
                        $"Method {method.Name} decorated with StageEvent cannot run before Parse; use RequestEvent to work on the request before it is parsed.";

                    return null;
                case StageEvent stage when !Enum.IsDefined(stage.Stage):
                    error = $"Method {method.Name} decorated with StageEvent does not name a Stage.";

                    return null;
            }

            var guid = Guid.Empty;

            if (attribute.Guid == null || Guid.TryParse(attribute.Guid, out guid))
            {
                return BuildHook();
            }

            error = $"Method {method.Name} decorated with {attribute.GetType().Name} has a Guid that is not valid.";

            return null;

            InlineScriptHook BuildHook()
            {
                return new InlineScriptHook
                {
                    Kind = attribute.Kind,
                    Phase = InlineScriptEventCatalogue.Normalise(attribute.Kind, attribute.Phase),
                    Stage = attribute is StageEvent stageEvent ? stageEvent.Stage : null,
                    Guid = guid,
                    Name = attribute.Name,
                    Priority = attribute.Priority,
                    MethodName = method.Name,
                    ArgumentType = parameters.Length == 2 ? parameters[1].ParameterType : null,
                    Script = inlineScript,
                    ExecuteAsyncDelegate = CompileHookDelegate(inlineScript.InlineScriptType, method)
                };
            }
        }

        private static string DescribeType(Type type)
        {
            return type.IsGenericType
                ? $"{type.Name[..type.Name.IndexOf('`')]}<{string.Join(", ", type.GetGenericArguments().Select(DescribeType))}>"
                : type.Name;
        }

        private static Func<object, EntityAnalysisModelInvoke.Context.Context, InlineScriptEvent, Task<bool>>
            CompileHookDelegate(Type type, MethodInfo methodInfo)
        {
            var instanceParam = Expression.Parameter(typeof(object), "instance");
            var contextParam = Expression.Parameter(typeof(EntityAnalysisModelInvoke.Context.Context), "context");
            var eventParam = Expression.Parameter(typeof(InlineScriptEvent), "inlineScriptEvent");
            var castInstance = Expression.Convert(instanceParam, type);
            var parameters = methodInfo.GetParameters();

            var methodCall = parameters.Length == 1
                ? Expression.Call(castInstance, methodInfo, contextParam)
                : Expression.Call(castInstance, methodInfo, contextParam,
                    Expression.Convert(eventParam, parameters[1].ParameterType));

            return Expression
                .Lambda<Func<object, EntityAnalysisModelInvoke.Context.Context, InlineScriptEvent, Task<bool>>>(
                    methodCall,
                    instanceParam,
                    contextParam,
                    eventParam
                ).Compile();
        }

        private static Func<object> CompileActivatorDelegate(EntityAnalysisModelInlineScript inlineScript)
        {
            return Expression.Lambda<Func<object>>(
                Expression.Convert(
                    Expression.New(inlineScript.InlineScriptType),
                    typeof(object)
                )
            ).Compile();
        }

        private static Func<object, EntityAnalysisModelInvoke.Context.Context, Task<bool>>
            CompileMethodDelegate(Type type, MethodInfo methodInfo)
        {
            var instanceParam = Expression.Parameter(typeof(object), "instance");
            var contextParam = Expression.Parameter(typeof(EntityAnalysisModelInvoke.Context.Context), "context");
            var castInstance = Expression.Convert(instanceParam, type);
            var methodCall = Expression.Call(castInstance, methodInfo, contextParam);

            return Expression
                .Lambda<Func<object, EntityAnalysisModelInvoke.Context.Context, Task<bool>>>(
                    methodCall,
                    instanceParam,
                    contextParam
                ).Compile();
        }

        private static Func<object, object> CompileGetValueDelegate(PropertyInfo p)
        {
            if (p.DeclaringType == null)
            {
                throw new ArgumentException($"Property '{p.Name}' has no DeclaringType.");
            }

            var instParam = Expression.Parameter(typeof(object), "instance");
            var castInstance = Expression.Convert(instParam, p.DeclaringType);
            var propertyAccess = Expression.Property(castInstance, p);
            var castResult = Expression.Convert(propertyAccess, typeof(object));

            return Expression.Lambda<Func<object, object>>(castResult, instParam).Compile();
        }

        private static void SetupInlineScriptDelegates(EntityAnalysisModelInlineScript inlineScript)
        {
            inlineScript.InlineScriptType =
                inlineScript.InlineScriptCompile.GetType(inlineScript.ClassName);

            if (inlineScript.InlineScriptType == null)
            {
                return;
            }

            inlineScript.PreProcessingMethodInfo =
                inlineScript.InlineScriptType.GetMethod("ExecuteAsync",
                    [typeof(EntityAnalysisModelInvoke.Context.Context)]);

            inlineScript.ActivatorDelegate = CompileActivatorDelegate(inlineScript);

            inlineScript.ExecuteAsyncDelegate = CompileMethodDelegate(
                inlineScript.InlineScriptType,
                inlineScript.PreProcessingMethodInfo);
        }
    }
}