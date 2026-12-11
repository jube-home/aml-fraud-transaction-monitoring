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

namespace Jube.Engine.Helpers
{
    using System;
    using System.Net.Http;
    using System.Net.Mail;
    using Exceptions;
    using MessagePack;
    using Models;
    using Npgsql;

    public static class RespMessageQueueFailure
    {
        public const string UniqueViolation = "23505";

        public static bool IsPermanent(Exception exception)
        {
            return Reason(exception) != null;
        }

        public static RespMessageQueueDeadLetterReason? Reason(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                switch (current)
                {
                    case RespMessageQueuePermanentException permanent:
                        return permanent.Reason;
                    case SmtpException smtp when IsPermanentSmtpStatus(smtp.StatusCode):
                    case HttpRequestException { StatusCode: not null } http
                        when IsPermanentHttpStatus((int)http.StatusCode.Value):
                        return RespMessageQueueDeadLetterReason.DestinationRejected;
                    case MessagePackSerializationException:
                        return RespMessageQueueDeadLetterReason.Undeserialisable;
                    case PostgresException postgres:
                        return postgres.SqlState switch
                        {
                            UniqueViolation or "23502" or "23503" or "23514" or "23P01" =>
                                RespMessageQueueDeadLetterReason.IntegrityViolation,
                            "22001" or "22003" or "22007" or "22008" or "22021" or "22P02" or "22P05" =>
                                RespMessageQueueDeadLetterReason.DataRejected,
                            _ => null
                        };
                }
            }

            return null;
        }

        public static bool IsPermanentSmtpStatus(SmtpStatusCode status)
        {
            return status is SmtpStatusCode.MailboxUnavailable or SmtpStatusCode.UserNotLocalTryAlternatePath
                or SmtpStatusCode.ExceededStorageAllocation or SmtpStatusCode.MailboxNameNotAllowed
                or SmtpStatusCode.TransactionFailed or SmtpStatusCode.SyntaxError
                or SmtpStatusCode.CommandNotImplemented or SmtpStatusCode.BadCommandSequence
                or SmtpStatusCode.CommandParameterNotImplemented or SmtpStatusCode.CommandUnrecognized;
        }

        public static bool IsPermanentHttpStatus(int? status)
        {
            return status is >= 400 and < 500 and not 408 and not 429;
        }

        public static string SqlState(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                if (current is PostgresException postgres)
                {
                    return postgres.SqlState;
                }
            }

            return null;
        }
    }
}
