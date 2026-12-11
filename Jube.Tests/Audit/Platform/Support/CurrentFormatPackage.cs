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
using Jube.Cryptography;
using Jube.Preservation.Models;
using MessagePack;

namespace Jube.Test.Audit.Platform.Support
{
    public static class CurrentFormatPackage
    {
        public const string Password = "ZzTestPassword1";

        public static Wrapper Wrap(Payload? payload = null)
        {
            return new Wrapper { Version = 1, Guid = Guid.NewGuid(), Payload = payload ?? new Payload() };
        }

        public static byte[] Build(Wrapper wrapper, string password = Password)
        {
            var options = MessagePackSerializerOptions.Standard.WithCompression(MessagePackCompression.Lz4BlockArray);
            var plain = MessagePackSerializer.Serialize(wrapper, options);

            return new JempAesEncryption(password).Encrypt(plain);
        }
    }
}
