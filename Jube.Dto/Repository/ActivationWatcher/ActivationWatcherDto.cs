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

using System.ComponentModel;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.Repository.ActivationWatcher
{
    [MessagePackObject]
    public sealed record ActivationWatcherDto(
        [property: Key(0)]
        [property: Description("Primary key of the ActivationWatcher row.")]
        int Id,
        [property: Key(1)]
        [property: Description("Tenant that owns this activation event.")]
        int? TenantRegistryId,
        [property: Key(2)]
        [property: Description("Name of the key/field that triggered the activation.")]
        string? Key,
        [property: Key(3)]
        [property: Description("Value of the key/field that triggered the activation.")]
        string? KeyValue,
        [property: Key(4)]
        [property: Description("Longitude associated with the activation, if geolocated.")]
        double? Longitude,
        [property: Key(5)]
        [property: Description("Latitude associated with the activation, if geolocated.")]
        double? Latitude,
        [property: Key(6)]
        [property: Description("Human-readable summary of the Activation Rule that fired.")]
        string? ActivationRuleSummary,
        [property: Key(7)]
        [property: Description("Rendered content shown for the response elevation, if any.")]
        string? ResponseElevationContent,
        [property: Key(8)]
        [property: Description("Numeric elevation of the response associated with the activation.")]
        double? ResponseElevation,
        [property: Key(9)]
        [property: Description("Background colour used to render this activation on the watcher UI.")]
        string? BackColor,
        [property: Key(10)]
        [property: Description("Foreground colour used to render this activation on the watcher UI.")]
        string? ForeColor,
        [property: Key(11)]
        [property: Description("UTC timestamp the activation was created.")]
        DateTime? CreatedDate,
        [property: Key(12)]
        [property: Description("Latitude of the previous location the engine saw for the same Key and KeyValue, " +
                               "whether or not that earlier activation was itself recorded; null when unknown.")]
        double? PreviousLatitude = null,
        [property: Key(13)]
        [property: Description("Longitude of the previous location the engine saw for the same Key and KeyValue; " +
                               "null when unknown.")]
        double? PreviousLongitude = null,
        [property: Key(14)]
        [property: Description("UTC time the engine saw the entity at the previous location; null when unknown.")]
        DateTime? PreviousCreatedDate = null,
        [property: Key(15)]
        [property: Description("Name of the response elevation range the ResponseElevation falls inside; null when " +
                               "it falls inside none.")]
        string? ResponseElevationName = null);
}