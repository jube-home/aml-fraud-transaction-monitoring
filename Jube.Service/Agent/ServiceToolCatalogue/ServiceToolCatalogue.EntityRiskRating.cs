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

using Jube.Service.Agent.Models;
using Jube.Service.Repository.EntityRiskRating;

namespace Jube.Service.Agent.ServiceToolCatalogue
{
    public static partial class ServiceToolCatalogue
    {
        static partial void AddEntityRiskRating(List<ServiceToolDescriptor> tools)
        {
            tools.AddRange(
            [
                new ServiceToolDescriptor(
                    "EntityRiskRatingGet", OperationKind.Read, true, false,
                    "Returns the current risk rating of an entity key (for example an Account value) and its " +
                    "version history.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingEvidenceGet", OperationKind.Read, true, false,
                    "Returns what the platform holds about an entity key and the tier that evidence suggests, " +
                    "with the factors behind it.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingListDue", OperationKind.Read, true, false,
                    "Lists the current ratings whose review date has passed or is due, so that they can be " +
                    "reviewed.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingListPending", OperationKind.Read, true, false,
                    "Lists the proposed ratings waiting for approval.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingSet", OperationKind.Write, false, false,
                    "Proposes a new risk rating (low, medium or high) for an entity key, with a mandatory " +
                    "reason.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingList", OperationKind.Read, true, false,
                    "Lists the current rating of every rated entity key, optionally narrowed by key field name " +
                    "and key value.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingProposeForCase", OperationKind.Write, false, false,
                    "Proposes a new risk rating for the entity key of a case, with a mandatory reason; it waits " +
                    "for a second person to approve it.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingRetract", OperationKind.Write, false, false,
                    "Withdraws the caller's own pending rating proposal before it is decided.",
                    EntityRiskRatingService.RequiredPermissions),
                new ServiceToolDescriptor(
                    "EntityRiskRatingImport", OperationKind.Write, false, false,
                    "Imports up to 500 institution-supplied ratings at once, recorded as Imported and taking " +
                    "effect at once rather than waiting for approval; it needs both the write and the approval " +
                    "permission.",
                    EntityRiskRatingService.RequiredPermissions)
            ]);
        }
    }
}
