import http.server
import json
import socketserver
import sys
import threading
import time


def record(path, entry):
    with open(path, "a") as handle:
        handle.write(json.dumps(entry) + "\n")


class SmtpHandler(socketserver.StreamRequestHandler):
    def handle(self):
        self.wfile.write(b"220 sink ESMTP\r\n")
        sender, recipients, data = None, [], []
        while True:
            line = self.rfile.readline()
            if not line:
                return
            text = line.decode("utf-8", "replace").rstrip("\r\n")
            verb = text[:4].upper()
            if verb in ("EHLO", "HELO"):
                self.wfile.write(b"250-sink\r\n250 OK\r\n")
            elif verb == "MAIL":
                sender = text[10:]
                self.wfile.write(b"250 OK\r\n")
            elif verb == "RCPT":
                recipients.append(text[8:])
                self.wfile.write(b"250 OK\r\n")
            elif verb == "DATA":
                self.wfile.write(b"354 End data with <CR><LF>.<CR><LF>\r\n")
                data = []
                while True:
                    body = self.rfile.readline()
                    if not body or body in (b".\r\n", b".\n"):
                        break
                    data.append(body.decode("utf-8", "replace").rstrip("\r\n"))
                subject = next((d[9:] for d in data if d.lower().startswith("subject: ")), "")
                record(self.server.log, {"kind": "smtp", "at": time.time(), "from": sender, "to": recipients,
                                         "subject": subject, "lines": len(data)})
                recipients = []
                self.wfile.write(b"250 OK queued\r\n")
            elif verb == "QUIT":
                self.wfile.write(b"221 Bye\r\n")
                return
            else:
                self.wfile.write(b"250 OK\r\n")


class HttpHandler(http.server.BaseHTTPRequestHandler):
    def answer(self):
        length = int(self.headers.get("Content-Length") or 0)
        body = self.rfile.read(length).decode("utf-8", "replace") if length else ""
        record(self.server.log, {"kind": "http", "at": time.time(), "method": self.command, "path": self.path, "body": body[:2000]})
        self.send_response(200)
        self.send_header("Content-Type", "application/json")
        self.end_headers()
        self.wfile.write(b"{}")

    do_GET = answer
    do_POST = answer
    do_PUT = answer

    def log_message(self, *args):
        pass


class Threaded(socketserver.ThreadingMixIn, socketserver.TCPServer):
    allow_reuse_address = True
    daemon_threads = True


class ThreadedHttp(socketserver.ThreadingMixIn, http.server.HTTPServer):
    allow_reuse_address = True
    daemon_threads = True


def main():
    log, smtp_port, http_port = sys.argv[1], int(sys.argv[2]), int(sys.argv[3])
    smtp = Threaded(("127.0.0.1", smtp_port), SmtpHandler)
    smtp.log = log
    web = ThreadedHttp(("127.0.0.1", http_port), HttpHandler)
    web.log = log
    threading.Thread(target=smtp.serve_forever, daemon=True).start()
    print("sinks ready", flush=True)
    web.serve_forever()


if __name__ == "__main__":
    main()
