import { readSession } from "./session";
import type { ProblemBody } from "./types";

export class ApiError extends Error {
  status: number;
  code: number | null;
  service: string | null;
  fields: Record<string, string[]>;

  constructor(status: number, body: ProblemBody | null) {
    super(body?.detail || body?.title || "Request failed.");
    this.status = status;
    this.code = body?.code ?? null;
    this.service = body?.service ?? null;
    this.fields = body?.errors ?? {};
  }
}

export async function api<T>(path: string, init: RequestInit = {}): Promise<T> {
  const headers = new Headers(init.headers);
  if (init.body && !headers.has("Content-Type")) headers.set("Content-Type", "application/json");
  const token = readSession()?.accessToken;
  if (token && !headers.has("Authorization")) headers.set("Authorization", `Bearer ${token}`);

  const response = await fetch(path, { ...init, headers });
  if (response.status === 204) return undefined as T;

  const text = await response.text();
  const data = text ? (JSON.parse(text) as T & ProblemBody) : null;
  if (!response.ok) throw new ApiError(response.status, data);
  return data as T;
}

export function money(amount: number | null | undefined, currency: string | null | undefined) {
  if (amount == null) return "Price on request";
  return new Intl.NumberFormat("en-US", {
    style: "currency",
    currency: currency || "USD",
  }).format(amount);
}
