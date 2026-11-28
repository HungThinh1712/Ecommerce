"use client";

import { useSyncExternalStore } from "react";
import { cartCount, subscribeCart } from "./cart";
import { readSession, subscribeSession } from "./session";
import type { ApiError } from "./api";

const nav = [
  { href: "/shop", label: "Sale" },
  { href: "/shop", label: "Jewelry" },
  { href: "/studio", label: "Studio" },
];

export function SiteFrame({ children }: { children: React.ReactNode }) {
  const session = useSyncExternalStore(subscribeSession, readSession, () => null);
  const count = useSyncExternalStore(subscribeCart, cartCount, () => 0);

  return (
    <div className="min-h-screen bg-white text-neutral-950">
      <div className="bg-black px-4 py-2 text-center text-[11px] font-medium uppercase tracking-[0.18em] text-white">
        Complimentary shipping on orders over $119
      </div>
      <header className="sticky top-0 z-20 border-b border-neutral-200 bg-white">
        <div className="mx-auto flex h-16 max-w-7xl items-center gap-6 px-4">
          <a href="/" className="text-xl font-semibold tracking-[0.18em]">LUMEN</a>
          <nav className="hidden flex-1 items-center justify-center gap-8 text-[13px] uppercase tracking-[0.14em] md:flex">
            {nav.map((item) => (
              <a key={item.label} href={item.href} className="hover:text-neutral-500">{item.label}</a>
            ))}
          </nav>
          <form action="/shop" className="ml-auto hidden md:block">
            <input
              name="search"
              aria-label="Search jewelry"
              placeholder="Search"
              className="h-9 w-40 rounded-full border border-neutral-300 px-4 text-sm outline-none focus:border-neutral-950"
            />
          </form>
          <a href="/account" className="text-sm" aria-label="Account">{session?.displayName ?? "Account"}</a>
          <a href="/orders" className="relative text-sm" aria-label="Bag">
            Bag
            {count > 0 ? <span className="ml-1 inline-flex h-5 min-w-5 items-center justify-center rounded-full bg-red-700 px-1 text-[11px] text-white">{count}</span> : null}
          </a>
        </div>
        <nav className="flex gap-5 overflow-x-auto border-t border-neutral-100 px-4 py-2 text-[12px] uppercase tracking-[0.14em] md:hidden">
          {nav.map((item) => (
            <a key={item.label} href={item.href}>{item.label}</a>
          ))}
        </nav>
      </header>
      <div className="grid border-b border-neutral-200 text-center text-[11px] uppercase tracking-[0.12em] text-neutral-600 sm:grid-cols-3">
        <p className="border-neutral-200 px-3 py-3 sm:border-r">Free shipping<br />Orders over $119</p>
        <p className="border-neutral-200 px-3 py-3 sm:border-r">Return and exchange<br />Within 30 days</p>
        <p className="px-3 py-3">One-year warranty<br />Every piece included</p>
      </div>
      <main>{children}</main>
      <footer className="mt-16 border-t border-neutral-200 bg-neutral-50">
        <div className="mx-auto grid max-w-7xl gap-8 px-4 py-12 sm:grid-cols-3">
          <div>
            <h2 className="text-xs font-semibold uppercase tracking-[0.16em]">The house</h2>
            <ul className="mt-4 space-y-2 text-sm text-neutral-600">
              <li><a href="/shop">Sale</a></li>
              <li><a href="/account">Account</a></li>
              <li><a href="/studio">Studio</a></li>
            </ul>
          </div>
          <div>
            <h2 className="text-xs font-semibold uppercase tracking-[0.16em]">Customer care</h2>
            <ul className="mt-4 space-y-2 text-sm text-neutral-600">
              <li><a href="/orders">Your bag</a></li>
              <li>Shipping on orders over $119</li>
              <li>Returns within 30 days</li>
            </ul>
          </div>
          <div>
            <h2 className="text-xs font-semibold uppercase tracking-[0.16em]">Visit</h2>
            <p className="mt-4 text-sm text-neutral-600">Maison Lumen. Fine jewelry, priced as shown.</p>
          </div>
        </div>
        <p className="border-t border-neutral-200 px-4 py-4 text-center text-xs text-neutral-500">Maison Lumen. All rights reserved.</p>
      </footer>
    </div>
  );
}

export function Problem({ error }: { error: unknown }) {
  const problem = error as ApiError;
  const fields = problem?.fields ? Object.values(problem.fields).flat() : [];
  return (
    <div className="a-problem" role="alert">
      <strong>
        {problem?.service ? problem.service : "Request failed"}
        {problem?.code ? ` · ${problem.code}` : ""}
      </strong>
      <p>{problem?.message || "The service could not complete that request."}</p>
      {fields.map((field) => (
        <p key={field}>{field}</p>
      ))}
    </div>
  );
}
