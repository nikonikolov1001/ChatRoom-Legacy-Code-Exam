from html.parser import HTMLParser
import re
import secrets
import ssl
import time
from http.cookiejar import CookieJar
from urllib.error import HTTPError, URLError
from urllib.parse import urlencode, urljoin, urlsplit
from urllib.request import build_opener, HTTPCookieProcessor, HTTPSHandler, ProxyHandler, Request


BASE_URL = "https://localhost:13369"


class Page(HTMLParser):
    def __init__(self, url, html):
        super().__init__()
        self.url = url
        self.html = html
        self.forms = []
        self.links = []
        self.current_form = None
        self.feed(html)

    def handle_starttag(self, tag, attrs):
        attributes = dict(attrs)
        if tag == "a" and "href" in attributes:
            self.links.append(attributes["href"])
        elif tag == "form":
            form = {
                "action": urljoin(self.url, attributes.get("action") or self.url),
                "fields": {},
                "labels": {},
            }
            self.forms.append(form)
            self.current_form = form
        elif self.current_form is not None and tag in ("input", "button") and "name" in attributes:
            name = attributes["name"]
            self.current_form["fields"][name] = attributes.get("value", "")
            self.current_form["labels"][name] = attributes.get("aria-label", "")

    def handle_endtag(self, tag):
        if tag == "form":
            self.current_form = None

    def form(self, action, user_label=None):
        for form in self.forms:
            if urlsplit(form["action"]).path.casefold() != action.casefold():
                continue
            if user_label is None or form["labels"].get("userId") == user_label:
                return form
        raise AssertionError(f"Missing form for {action} ({user_label}) on {self.url}")


class Session:
    def __init__(self):
        # The isolated loopback app uses a fresh development certificate.
        context = ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
        context.check_hostname = False
        context.verify_mode = ssl.CERT_NONE
        self.opener = build_opener(ProxyHandler({}), HTTPCookieProcessor(CookieJar()), HTTPSHandler(context))

    def visit(self, path, fields=None, expected=200):
        url = urljoin(BASE_URL, path)
        assert urlsplit(url).netloc == urlsplit(BASE_URL).netloc, url
        request = Request(url, data=urlencode(fields).encode() if fields is not None else None)
        try:
            response = self.opener.open(request, timeout=10)
        except HTTPError as error:
            response = error
        with response:
            assert response.status == expected, f"{request.method} {path}: expected {expected}, got {response.status}"
            return Page(response.geturl(), response.read().decode("utf-8", errors="replace"))

    def submit(self, form, fields=None, expected=200):
        token = form["fields"].get("__RequestVerificationToken")
        assert token, f"No validation token on {form['action']}"
        values = {"__RequestVerificationToken": token}
        values.update(fields or {})
        return self.visit(form["action"], values, expected=expected)

    def login(self, username, password):
        path = "/Identity/Account/Login"
        form = self.visit(path).form(path)
        home = self.submit(form, {"Input.Username": username, "Input.Password": password})
        assert f"Welcome, {username}" in home.html, "Login did not return to the signed-in homepage."
        return home


def check_chatroom():
    guest = Session()
    for _ in range(50):
        try:
            assert "A Place for Your Messages" in guest.visit("/").html
            break
        except URLError:
            time.sleep(1)
    else:
        raise AssertionError("The web application did not start.")
    print("Application started using a fresh SQL Server LocalDB database.", flush=True)

    member = Session()
    username = "exam" + secrets.token_hex(4)
    password = secrets.token_urlsafe(11)
    register = "/Identity/Account/Register"
    registered_home = member.submit(member.visit(register).form(register), {
        "Input.Username": username,
        "Input.Email": f"{username}@example.com",
        "Input.Password": password,
        "Input.ConfirmPassword": password,
    })
    assert f"Welcome, {username}" in registered_home.html
    member.submit(registered_home.form("/Identity/Account/Logout"))
    member.login(username, password)
    before = guest.login("guest", "guest")
    assert "Our Journey to London" in before.html
    assert "Informatics University Group" in before.html
    print("Registration, logout, login, and seeded room listing passed.", flush=True)

    create_path = "/ChatRoom/Create"
    after = guest.submit(guest.visit(create_path).form(create_path), {"Name": "Exam verification room"})
    assert "Exam verification room" in after.html
    detail_links = set(after.links) - set(before.links)
    details = next(link for link in detail_links if re.fullmatch(r"/ChatRoom/Details/\d+", link, re.IGNORECASE))
    room_id = details.split("/")[-1]
    room = guest.visit(details)
    assert "No messages yet!" in room.html
    assert "<p>guest</p>" in room.html

    post_message = "/Messages/Create"
    room = guest.submit(room.form(post_message), {"NewMessage": "Message from room owner"})
    assert "Message from room owner" in room.html

    edit = f"/ChatRoom/Edit/{room_id}"
    updated_home = guest.submit(guest.visit(edit).form(edit), {"Name": "Renamed verification room"})
    assert "Renamed verification room" in updated_home.html
    assert "Exam verification room" not in updated_home.html
    print("Room creation, owner membership, message posting, and editing passed.", flush=True)

    add_path = "/ChatRoom/AddUser"
    remove_path = "/ChatRoom/RemoveUser"
    add_link = next(link for link in room.links if urlsplit(link).path == add_path)
    remove_link = next(link for link in room.links if urlsplit(link).path == remove_path)
    add = guest.visit(add_link).form(add_path, f"add {username}")
    added = guest.submit(add, {"userId": add["fields"]["userId"]})
    assert f"<p>{username}</p>" in added.html
    guest.submit(add, {"userId": add["fields"]["userId"]}, expected=409)

    assert "Renamed verification room" in member.visit("/").html
    member_room = member.visit(details)
    assert add_link not in member_room.links and remove_link not in member_room.links
    member.visit(add_link, expected=401)
    member.visit(remove_link, expected=401)
    member.submit(member_room.form(post_message), {"NewMessage": "Message from added member"})
    assert "Message from added member" in guest.visit(details).html

    remove = guest.visit(remove_link).form(remove_path, f"remove {username}")
    removed = guest.submit(remove, {"userId": remove["fields"]["userId"]})
    assert f"<p>{username}</p>" not in removed.html
    assert "<p>guest</p>" in removed.html
    assert "Renamed verification room" not in member.visit("/").html
    member.visit(details, expected=401)
    print("Adding and removing users, duplicate-add handling, and access controls passed.", flush=True)

    delete = f"/ChatRoom/Delete/{room_id}"
    deleted = guest.submit(guest.visit(delete).form(delete))
    assert "Renamed verification room" not in deleted.html
    guest.visit(details, expected=404)
    print("Room deletion passed.", flush=True)


if __name__ == "__main__":
    check_chatroom()
