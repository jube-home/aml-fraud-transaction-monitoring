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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.App.Code.Authorization.Models;
using Jube.Test.Infrastructure.EndpointCatalogue;
using Jube.Test.Security.PenTest;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace Jube.Test.Security.Permissions;

[Trait("Category", "Unit")]
public sealed class EndpointPermissionGateAuditTests
{
    private const string InvokePrefix = "/api/Invoke/";

    private static readonly Regex parameterPolicies = new(@"\{([^}:=?]+)[^}]*\}", RegexOptions.Compiled);

    private static readonly Lazy<IReadOnlyList<RouteEndpoint>> apiEndpoints = new(() =>
    [
        .. EndpointCatalogue.Instance.Endpoints
            .Where(endpoint => Template(endpoint).StartsWith("/api/", StringComparison.OrdinalIgnoreCase))
    ]);

    [Fact]
    public void TheCatalogueMapsEveryEndpointAndSeesTheGates()
    {
        EndpointCatalogue.Instance.Failures.Should().BeEmpty();
        apiEndpoints.Value.Should().NotBeEmpty();

        apiEndpoints.Value.Where(IsGated).Should().NotBeEmpty();
    }

    [Fact]
    public void EveryApiEndpointIsGatedByAPermissionOrTheLandlordUnlessItIsAllowed()
    {
        var restricted = RestrictedRowsOfTheAccessAllowList();

        var unexplained = Ungated()
            .Where(key =>
                !restricted.Contains(key) && !IsInvoke(key) && !PenTestAnonymousAllowList.IsAllowed(PathOf(key)))
            .Order(StringComparer.Ordinal)
            .ToList();

        unexplained.Should().BeEmpty(
            "every /api endpoint is gated with RequirePermission or RequireLandlord before it binds anything, unless " +
            "it is anonymous (PenTestAnonymousAllowList), the invoke surface, or a restricted row of " +
            ".github/zap/access-allowed.tsv; ungated: " + string.Join("; ", unexplained));
    }

    [Fact]
    public void EveryRestrictedRowOfTheAccessAllowListIsAnUngatedEndpoint()
    {
        var ungated = Ungated();

        var stale = RestrictedRowsOfTheAccessAllowList()
            .Where(key => !ungated.Contains(key))
            .Order(StringComparer.Ordinal)
            .ToList();

        stale.Should().BeEmpty(
            "a restricted row of .github/zap/access-allowed.tsv names an endpoint that is gated or no longer " +
            "exists, so the list is stale: " + string.Join("; ", stale));
    }

    [Fact]
    public void EveryAnonymousEndpointIsOnTheAnonymousAllowListAndEveryEntryStillMatchesOne()
    {
        var anonymous = apiEndpoints.Value
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null)
            .ToList();

        var unlisted = anonymous
            .Where(endpoint => !PenTestAnonymousAllowList.IsAllowed(Template(endpoint)))
            .SelectMany(Keys)
            .Order(StringComparer.Ordinal)
            .ToList();

        var stale = PenTestAnonymousAllowList.Routes
            .Where(entry => !anonymous.Any(endpoint => Covers(entry.Prefix, Template(endpoint))))
            .Select(entry => entry.Prefix)
            .ToList();

        var listedButSignedIn = apiEndpoints.Value
            .Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() == null &&
                               !IsGated(endpoint) &&
                               PenTestAnonymousAllowList.IsAllowed(Template(endpoint)))
            .SelectMany(Keys)
            .Where(key => !RestrictedRowsOfTheAccessAllowList().Contains(key))
            .Order(StringComparer.Ordinal)
            .ToList();

        unlisted.Should().BeEmpty("an anonymous endpoint must be on PenTestAnonymousAllowList: " +
                                  string.Join("; ", unlisted));
        stale.Should().BeEmpty("an entry of PenTestAnonymousAllowList matches no anonymous endpoint: " +
                               string.Join("; ", stale));
        listedButSignedIn.Should().BeEmpty(
            "an ungated endpoint that needs a signed-in caller cannot pass the audit on the anonymous list; it is " +
            "gated or it is a restricted row of access-allowed.tsv: " + string.Join("; ", listedButSignedIn));
    }

    [Fact]
    public void TheInvokeSurfaceIsSignedInAndNeverAnonymous()
    {
        var invoke = apiEndpoints.Value
            .Where(endpoint => Template(endpoint).StartsWith(InvokePrefix, StringComparison.OrdinalIgnoreCase))
            .ToList();

        invoke.Should().NotBeEmpty();

        invoke.Where(endpoint => endpoint.Metadata.GetMetadata<IAllowAnonymous>() != null ||
                                 !endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any())
            .SelectMany(Keys)
            .Should().BeEmpty("the invoke surface answers only to an API key or a session");
    }

    [Fact]
    public void EveryUngatedEndpointThatIsNotAnonymousStillNeedsASignedInCaller()
    {
        apiEndpoints.Value
            .Where(endpoint => !IsGated(endpoint) &&
                               endpoint.Metadata.GetMetadata<IAllowAnonymous>() == null &&
                               !endpoint.Metadata.GetOrderedMetadata<IAuthorizeData>().Any() &&
                               !endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>().Any())
            .SelectMany(Keys)
            .Should().BeEmpty("an endpoint that is neither gated nor anonymous still requires authorization");
    }

    private static bool IsGated(RouteEndpoint endpoint)
    {
        return endpoint.Metadata.GetOrderedMetadata<AuthorizationPolicy>()
            .SelectMany(policy => policy.Requirements)
            .Any(requirement => requirement is PermissionRequirement or LandlordRequirement);
    }

    private static HashSet<string> Ungated()
    {
        return apiEndpoints.Value
            .Where(endpoint => !IsGated(endpoint))
            .SelectMany(Keys)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static HashSet<string> RestrictedRowsOfTheAccessAllowList()
    {
        var file = Path.Combine(PenTestPaths.RepositoryRoot, ".github", "zap", "access-allowed.tsv");

        return File.ReadAllLines(file)
            .Where(line => !line.StartsWith('#'))
            .Select(line => line.Split('\t'))
            .Where(fields => fields is ["restricted", _, _, _, ..])
            .Select(fields => Key(fields[1], fields[2]))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    private static IEnumerable<string> Keys(RouteEndpoint endpoint)
    {
        var template = Template(endpoint);

        return (endpoint.Metadata.GetMetadata<IHttpMethodMetadata>()?.HttpMethods ?? ["GET"])
            .Select(method => Key(method, template));
    }

    private static string Template(RouteEndpoint endpoint)
    {
        return parameterPolicies.Replace(EndpointCatalogue.Normalise(endpoint.RoutePattern), "{$1}");
    }

    private static string Key(string method, string template)
    {
        var path = template.Length > 1 ? template.TrimEnd('/') : template;

        return method.ToUpperInvariant() + " " + path;
    }

    private static string PathOf(string key)
    {
        return key[(key.IndexOf(' ') + 1)..];
    }

    private static bool IsInvoke(string key)
    {
        return PathOf(key).StartsWith(InvokePrefix, StringComparison.OrdinalIgnoreCase);
    }

    private static bool Covers(string prefix, string template)
    {
        var pattern = template.TrimStart('/');

        return pattern.Equals(prefix, StringComparison.OrdinalIgnoreCase) ||
               pattern.StartsWith(prefix + "/", StringComparison.OrdinalIgnoreCase);
    }
}