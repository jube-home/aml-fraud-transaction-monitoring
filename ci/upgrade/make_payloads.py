import json
import os

HERE = os.path.join(os.path.dirname(os.path.abspath(__file__)), "payloads")


def client(n, account, amount, country="GB", merchant="M-100", email="person@example.com", device=None, extra=None, drop=None):
    body = {"AccountId": account, "TxnId": f"ZZT{n:04d}", "TxnDateTime": f"2026-12-01T10:{n:02d}:00", "Amount": str(amount),
            "card": {"bin": f"4{n:05d}"}, "Email": email, "MerchantId": merchant, "Country": country,
            "Latitude": "51.5", "Longitude": "-0.12", "IP": f"10.0.0.{n}", "DeviceId": device or f"DEV-{account}",
            "FirstName": "Alex", "LastName": f"Client{n}"}
    body.update(extra or {})
    for key in drop or []:
        body.pop(key, None)
    return body


def main():
    os.makedirs(HERE, exist_ok=True)
    plan = []
    for n in range(1, 6):
        plan.append(client(n, "ACC-VEL", 100 + n))
    plan.append(client(6, "ACC-HIGH", 6000))
    plan.append(client(7, "ACC-ZERO", 0))
    plan.append(client(8, "ACC-BLOCK", 120, merchant="M-BLOCK-1"))
    plan.append(client(9, "ACC-BLOCK", 130, merchant="M-BLOCK-2"))
    plan.append(client(10, "ACC-NG", 60, country="NG", device="DEV-NG-1"))
    plan.append(client(11, "ACC-NG", 70, country="NG", device="DEV-NG-1"))
    plan.append(client(12, "ACC-GMAIL", 700, email="someone@gmail.com"))
    plan.append(client(13, "ACC-GMAIL", 300, email="someone@gmail.com"))
    plan.append(client(14, "ACC-SUPPRESSED", 9000, country="NG"))
    plan.append(client(15, "ACC-RULE-SUPPRESSED", 80, country="NG", device="DEV-NG-2"))
    plan.append(client(16, "ACC-SUM", 9000))
    plan.append(client(17, "ACC-SUM", 2000))
    plan.append(dict(plan[-1]))
    plan.append(client(19, "ACC-DEFAULT", 50, drop=["Email", "Country"]))
    plan.append(client(20, "ACC-US", 20, country="US"))
    for n in range(21, 41):
        account = ["ACC-VEL", "ACC-NG", "ACC-HIGH", "ACC-BLOCK", "ACC-PLAIN"][n % 5]
        country = "NG" if account == "ACC-NG" else "GB"
        merchant = "M-BLOCK-1" if account == "ACC-BLOCK" and n % 2 else "M-200"
        amount = 5500 if account == "ACC-HIGH" else 40 + n
        plan.append(client(n, account, amount, country=country, merchant=merchant, device="DEV-NG-1" if country == "NG" else None))
    for index, body in enumerate(plan, start=1):
        with open(os.path.join(HERE, f"client-{index:02d}.json"), "w") as handle:
            json.dump(body, handle, indent=1)
    example = json.load(open(os.path.join(HERE, "example-template.json")))
    for n in range(1, 11):
        body = dict(example)
        body.update({"AccountId": f"EX-{n % 3}", "TxnId": f"EXT{n:04d}", "CurrencyAmount": str(50 * n),
                     "IP": "123.456.789.123" if n == 4 else f"10.1.1.{n}", "Email": "a@gmail.com" if n % 2 else "b@example.com",
                     "BillingFirstName": "Robert", "BillingLastName": "Mugabe" if n == 5 else "Smith"})
        with open(os.path.join(HERE, f"example-{n:02d}.json"), "w") as handle:
            json.dump(body, handle, indent=1)


if __name__ == "__main__":
    main()
