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

namespace Jube.RespMessageQueue.Models
{
    public enum RespMessageQueueName
    {
        Archive = 1,
        Case = 2,
        ActivationWatcher = 3,
        Notification = 4,
        Webhook = 5,
        Process = 6,
        Tag = 7,
        AsyncInvoke = 8,
        Graph = 9,
        HoldLeg = 10
    }
}
