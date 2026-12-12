import { act, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { afterEach, describe, expect, it, vi } from "vitest";
import { FIXED_NOW, health } from "../test/health";
import { App } from "./App";
import { STATUS_TIMEOUT_MS } from "./use-system-status";

describe("SystemStatus", () => {
  afterEach(() => {
    vi.useRealTimers();
  });

  it("healthy", async () => {
    health.ok();
    render(<App now={FIXED_NOW} />);

    const status = screen.getByRole("status");
    expect(await screen.findByText("API ✓ çalışıyor")).toBeInTheDocument();
    expect(status).toHaveTextContent("Sistem durumu: API ✓ çalışıyor Veritabanı ✓ çalışıyor");
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("loading on open and on retry", async () => {
    health.apiDown();
    const user = userEvent.setup();
    render(<App now={FIXED_NOW} />);

    expect(screen.getByRole("status")).toHaveTextContent("Sistem durumu: kontrol ediliyor…");
    expect(screen.getAllByTestId("skeleton")).toHaveLength(4);
    await screen.findByRole("alert");

    health.never();
    await user.click(screen.getByRole("button", { name: "Tekrar dene" }));

    expect(screen.getByRole("status")).toHaveTextContent("Sistem durumu: kontrol ediliyor…");
    expect(screen.getAllByTestId("skeleton")).toHaveLength(4);
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("api unreachable", async () => {
    health.apiDown();
    render(<App now={FIXED_NOW} />);

    const alert = await screen.findByRole("alert");
    expect(alert).toHaveTextContent("API'ye ulaşılamıyor.");
    expect(screen.getByRole("button", { name: "Tekrar dene" })).toBeInTheDocument();
    expect(screen.getByRole("status")).toHaveTextContent("API ✕ ulaşılamıyor Veritabanı — bilinmiyor");
    expect(screen.getByRole("heading", { name: "Çeyreğin durumu" })).toBeInTheDocument();
  });

  it("api unexpected status counts as unreachable", async () => {
    health.gatewayError();
    render(<App now={FIXED_NOW} />);

    expect(await screen.findByRole("alert")).toHaveTextContent("API'ye ulaşılamıyor.");
  });

  it("api timeout after 5s", async () => {
    vi.useFakeTimers({ toFake: ["setTimeout", "clearTimeout"] });
    health.never();
    render(<App now={FIXED_NOW} />);

    await act(async () => {
      await vi.advanceTimersByTimeAsync(STATUS_TIMEOUT_MS - 1);
    });
    expect(screen.getByRole("status")).toHaveTextContent("kontrol ediliyor…");

    await act(async () => {
      await vi.advanceTimersByTimeAsync(1);
    });
    vi.useRealTimers();
    expect(await screen.findByRole("alert")).toHaveTextContent("API'ye ulaşılamıyor.");
    expect(STATUS_TIMEOUT_MS).toBe(5000);
  });

  it("retry re-runs check", async () => {
    health.apiDown();
    const user = userEvent.setup();
    render(<App now={FIXED_NOW} />);
    await screen.findByRole("alert");

    health.ok();
    await user.click(screen.getByRole("button", { name: "Tekrar dene" }));

    expect(await screen.findByText("Veritabanı ✓ çalışıyor")).toBeInTheDocument();
    expect(screen.queryByRole("alert")).not.toBeInTheDocument();
  });

  it("database down", async () => {
    health.dbDown();
    render(<App now={FIXED_NOW} />);

    expect(await screen.findByRole("alert")).toHaveTextContent("Veritabanına ulaşılamıyor.");
    expect(screen.getByRole("status")).toHaveTextContent("API ✓ çalışıyor Veritabanı ✕ ulaşılamıyor");
    expect(screen.getByRole("button", { name: "Tekrar dene" })).toBeInTheDocument();
  });
});
