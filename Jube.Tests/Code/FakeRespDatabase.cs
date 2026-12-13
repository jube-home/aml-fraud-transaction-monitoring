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
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Jube.ResilientRespConnection.Interfaces;
using StackExchange.Redis;

namespace Jube.Test.Code;

public class FakeRespDatabase : DispatchProxy
{
    public ConcurrentDictionary<string, byte[]> Strings { get; set; } = new();
    public ConcurrentDictionary<string, ConcurrentDictionary<string, string>> Hashes { get; set; } = new();
    public ConcurrentBag<string> Expired { get; set; } = [];
    public int[] Calls { get; set; } = new int[1];

    public static IHybridResilientRespDatabase Create(FakeRespDatabase shared)
    {
        var proxy = DispatchProxy.Create<IHybridResilientRespDatabase, FakeRespDatabase>();
        var fake = Unsafe.As<FakeRespDatabase>(proxy);

        fake.Calls = shared.Calls;
        fake.Strings = shared.Strings;
        fake.Hashes = shared.Hashes;
        fake.Expired = shared.Expired;

        return proxy;
    }

    private async IAsyncEnumerable<HashEntry> ScanAsync(string key)
    {
        if (Hashes.TryGetValue(key, out var fields))
        {
            foreach (var pair in fields.ToArray())
            {
                yield return new HashEntry(pair.Key, pair.Value);
            }
        }

        await Task.CompletedTask;
    }

    private async IAsyncEnumerable<RedisKey> KeyScanAsync(string pattern)
    {
        var prefix = pattern.TrimEnd('*');

        foreach (var key in Hashes.Where(pair => !pair.Value.IsEmpty).Select(pair => pair.Key)
                     .Concat(Strings.Keys).Distinct().ToArray())
        {
            if (key.StartsWith(prefix, StringComparison.Ordinal))
            {
                yield return key;
            }
        }

        await Task.CompletedTask;
    }

    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        Interlocked.Increment(ref Calls[0]);

        switch (targetMethod!.Name)
        {
            case "KeyExistsAsync":
                return Task.FromResult(Strings.ContainsKey(args![0]!.ToString()!));
            case "StringSetAsync":
                Strings[args![0]!.ToString()!] = (byte[]?)(RedisValue)args[1]! ?? [];
                return Task.FromResult(true);
            case "StringGetAsync":
                return Task.FromResult(Strings.TryGetValue(args![0]!.ToString()!, out var bytes)
                    ? (RedisValue)bytes
                    : RedisValue.Null);
            case "HashSet" when args![1] is HashEntry[] entries:
                var hash = Hashes.GetOrAdd(args[0]!.ToString()!, _ => new ConcurrentDictionary<string, string>());

                foreach (var entry in entries)
                {
                    hash[entry.Name.ToString()] = entry.Value.ToString();
                }

                return null;
            case "HashSetAsync":
                Hashes.GetOrAdd(args![0]!.ToString()!, _ => new ConcurrentDictionary<string, string>())
                    [args[1]!.ToString()!] = args[2]!.ToString()!;

                return Task.FromResult(true);
            case "HashSet":
                Hashes.GetOrAdd(args[0]!.ToString()!, _ => new ConcurrentDictionary<string, string>())
                    [args[1]!.ToString()!] = args[2]!.ToString()!;

                return null;
            case "HashScanAsync":
                return ScanAsync(args![0]!.ToString()!);
            case "KeyScanAsync":
                return KeyScanAsync(args![0]!.ToString()!);
            case "HashDeleteAsync" when args![1] is RedisValue[] names:
                var removed = 0L;

                foreach (var name in names)
                {
                    if (Hashes.TryGetValue(args[0]!.ToString()!, out var existing)
                        && existing.TryRemove(name.ToString(), out _))
                    {
                        removed++;
                    }
                }

                return Task.FromResult(removed);
            case "HashDeleteAsync":
                return Task.FromResult(Hashes.TryGetValue(args[0]!.ToString()!, out var holder)
                                       && holder.TryRemove(args[1]!.ToString()!, out _));
            case "KeyExpireAsync":
                Expired.Add(args![0]!.ToString()!);

                return Task.FromResult(Strings.TryRemove(args[0]!.ToString()!, out _));
            case "HashGetAsync":
                return Task.FromResult(Hashes.TryGetValue(args![0]!.ToString()!, out var fields)
                                       && fields.TryGetValue(args[1]!.ToString()!, out var value)
                    ? (RedisValue)value
                    : RedisValue.Null);
            default:
                throw new NotSupportedException(targetMethod.Name);
        }
    }
}