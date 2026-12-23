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

namespace Jube.Case
{
    using System.Net;
    using System.Net.Mail;
    using System.Web;
    using DynamicEnvironment;
    using log4net;

    public class SendMail(DynamicEnvironment dynamicEnvironment, ILog log)
    {
        public void Send(string toEmail, string subject, string body)
        {
            TrySend(toEmail, subject, body, true);
        }

        public DispatchResult TrySend(string toEmail, string subject, string body, bool decodeBody)
        {
            try
            {
                using var smtpServer = new SmtpClient();
                using var eMail = new MailMessage();
                smtpServer.UseDefaultCredentials = false;

                smtpServer.Credentials = new NetworkCredential(dynamicEnvironment.AppSettings("SMTPUser"),
                    dynamicEnvironment.AppSettings("SMTPPassword"));

                smtpServer.Port = int.Parse(dynamicEnvironment.AppSettings("SMTPPort"));
                smtpServer.EnableSsl = true;
                smtpServer.Host = dynamicEnvironment.AppSettings("SMTPHost");

                eMail.From = new MailAddress(dynamicEnvironment.AppSettings("SMTPFrom"));
                eMail.To.Add(toEmail);
                eMail.Subject = subject;
                eMail.IsBodyHtml = true;
                eMail.Body = decodeBody ? HttpUtility.UrlDecode(body) : body;
                smtpServer.Send(eMail);

                return DispatchResult.Success();
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error(ex.ToString());

                return DispatchResult.Failure($"{ex.GetType().Name}: {ex.Message}");
            }
        }
    }
}