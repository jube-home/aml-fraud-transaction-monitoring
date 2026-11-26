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

namespace Jube.Process.Fluxnova.Models
{
    public sealed class FluxnovaOptions
    {
        public required Uri BaseUri { get; init; }
        public required string Username { get; init; }
        public required string Password { get; init; }
        public TimeSpan RequestTimeout { get; init; } = TimeSpan.FromSeconds(30);
        public TimeSpan AuthenticationBackoff { get; init; } = TimeSpan.FromSeconds(60);
        public TimeSpan LongPollSlack { get; init; } = TimeSpan.FromSeconds(15);

        public Uri NormalisedBaseUri
        {
            get
            {
                var text = BaseUri.AbsoluteUri;

                return text.EndsWith('/') ? BaseUri : new Uri(text + "/");
            }
        }
    }
}
