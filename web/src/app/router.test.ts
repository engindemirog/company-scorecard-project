import { render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { createElement } from "react";
import { afterEach, beforeEach, describe, expect, it } from "vitest";
import { at, auth, sent } from "../test/auth";
import { FIXED_NOW, health } from "../test/health";
import { Root } from "./App";
import { loginHref, parseRoute, safeReturnUrl } from "./router";

const renderRoot = () => render(createElement(Root, { now: FIXED_NOW }));

describe("router (spec 0002, Gereksinim 6, 8)", () => {
  beforeEach(() => {
    sent.length = 0;
    health.ok();
  });
  afterEach(() => at("/"));

  it("signed-in user on /giris goes to karne", async () => {
    auth.signedIn();
    at("/giris");
    renderRoot();

    expect(await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" })).toBeInTheDocument();
    expect(window.location.pathname).toBe("/");
  });

  it("signed-in user on /kayit goes to karne", async () => {
    auth.signedIn();
    at("/kayit");
    renderRoot();

    await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" });
    expect(window.location.pathname).toBe("/");
  });

  it("signed-out user on a protected page goes to login without the expired notice", async () => {
    auth.signedOut();
    at("/");
    renderRoot();

    await screen.findByRole("heading", { name: "Giriş yapın" });
    expect(window.location.pathname + window.location.search).toBe("/giris");
    expect(screen.queryByRole("status")).not.toBeInTheDocument();
  });

  it("expired session returns to requested page", async () => {
    auth.signedOut("session_expired");
    auth.loginOk("/karne?ceyrek=4");
    at("/karne?ceyrek=4");
    const user = userEvent.setup();
    renderRoot();

    expect(await screen.findByRole("status")).toHaveTextContent("Oturumunuz sona erdi.");
    expect(window.location.search).toBe("?returnUrl=%2Fkarne%3Fceyrek%3D4&expired=1");
    await user.type(screen.getByLabelText("E-posta"), "ayse@atlasmuhendislik.com.tr");
    await user.type(screen.getByLabelText("Parola"), "uzun-bir-parola-123");
    await user.click(screen.getByRole("button", { name: "Giriş yap" }));

    await screen.findByRole("button", { name: "Ayşe Yılmaz (Sahip)" });
    expect(sent[0]?.body).toMatchObject({ returnUrl: "/karne?ceyrek=4" });
    expect(window.location.pathname + window.location.search).toBe("/karne?ceyrek=4");
  });

  it("an external return address is ignored", () => {
    expect(parseRoute("/giris", "?returnUrl=https%3A%2F%2Fkotu.example")).toEqual({
      name: "login",
      returnUrl: "/",
      expired: false,
    });
    for (const bad of [
      "https://kotu.example",
      "//kotu.example",
      "/\\kotu.example",
      "javascript:alert(1)",
      "/giris",
      "/kayit?x=1",
      "/a\nb",
    ]) {
      expect(safeReturnUrl(bad)).toBe("/");
    }
    expect(safeReturnUrl("/karne#q4")).toBe("/karne#q4");
    expect(loginHref("/", false)).toBe("/giris");
    expect(loginHref("//kotu.example", true)).toBe("/giris?expired=1");
  });
});
