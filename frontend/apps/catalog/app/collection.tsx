"use client";

import { useEffect, useMemo, useState } from "react";
import { useSearchParams } from "next/navigation";
import { api, money, type Category, type ProductListItem, type ProductPage } from "@atelier/ui";

type SortKey = "recommended" | "price-asc" | "price-desc" | "name";

export function Collection() {
  const searchParams = useSearchParams();
  const [search, setSearch] = useState(searchParams.get("search") ?? "");
  const [query, setQuery] = useState(searchParams.get("search") ?? "");
  const [categoryId, setCategoryId] = useState("");
  const [categories, setCategories] = useState<Category[]>([]);
  const [pageNumber, setPageNumber] = useState(1);
  const [page, setPage] = useState<ProductPage | null>(null);
  const [sort, setSort] = useState<SortKey>("recommended");
  const [inStockOnly, setInStockOnly] = useState(false);
  const [filtersOpen, setFiltersOpen] = useState(false);
  const [error, setError] = useState("");
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    const next = searchParams.get("search") ?? "";
    setSearch(next);
    setQuery(next);
    setPageNumber(1);
  }, [searchParams]);

  useEffect(() => {
    api<Category[]>("/api/v1/categories").then(setCategories).catch(() => setCategories([]));
  }, []);

  useEffect(() => {
    const params = new URLSearchParams({ page: String(pageNumber), pageSize: "12" });
    if (query) params.set("search", query);
    if (categoryId) params.set("categoryId", categoryId);
    setLoading(true);
    api<ProductPage>(`/api/v1/products?${params}`)
      .then((result) => {
        setPage(result);
        setError("");
      })
      .catch((reason: Error) => setError(reason.message))
      .finally(() => setLoading(false));
  }, [query, categoryId, pageNumber]);

  const items = useMemo(() => {
    const source = (page?.items ?? []).filter((item) => !inStockOnly || item.inStock);
    const ranked = [...source];
    if (sort === "price-asc") ranked.sort((a, b) => (a.fromPrice ?? 0) - (b.fromPrice ?? 0));
    if (sort === "price-desc") ranked.sort((a, b) => (b.fromPrice ?? 0) - (a.fromPrice ?? 0));
    if (sort === "name") ranked.sort((a, b) => a.name.localeCompare(b.name));
    return ranked;
  }, [page, sort, inStockOnly]);

  const pageCount = Math.max(1, Math.ceil((page?.totalCount ?? 0) / 12));

  return (
    <div>
      <div className="mx-auto max-w-7xl px-4 pt-4 text-xs text-neutral-500">
        <a href="/" className="hover:text-neutral-950">Home</a>
        <span> / </span>
        <span className="text-neutral-950">Sale</span>
      </div>
      <section className="mx-auto mt-4 max-w-7xl px-4">
        <div className="flex min-h-44 items-center justify-between bg-gradient-to-r from-amber-950 via-amber-700 to-amber-300 px-8 py-10 text-white">
          <div>
            <p className="text-xs uppercase tracking-[0.22em]">House sale</p>
            <h1 className="mt-2 font-serif text-4xl">Fine jewelry, clearly priced</h1>
            <p className="mt-2 max-w-md text-sm text-amber-50">Pieces published from the studio, shown with the price the catalog returns.</p>
          </div>
        </div>
      </section>
      <section className="mx-auto max-w-7xl px-4 py-6">
        <div className="flex flex-wrap items-center gap-4 border-b border-neutral-200 pb-4">
          <button type="button" className="text-sm font-medium" onClick={() => setFiltersOpen((open) => !open)}>
            Filters {filtersOpen ? "−" : "+"}
          </button>
          <label className="flex items-center gap-2 text-sm">
            <span>In stock</span>
            <input type="checkbox" checked={inStockOnly} onChange={(event) => setInStockOnly(event.target.checked)} />
          </label>
          <label className="ml-auto flex items-center gap-2 text-sm">
            Sort by
            <select className="h-10 min-w-40 border border-neutral-300 px-2" value={sort} onChange={(event) => setSort(event.target.value as SortKey)}>
              <option value="recommended">Recommend</option>
              <option value="price-asc">Price, low to high</option>
              <option value="price-desc">Price, high to low</option>
              <option value="name">Name</option>
            </select>
          </label>
        </div>
        {filtersOpen ? (
          <form
            className="flex flex-wrap gap-3 border-b border-neutral-200 py-4"
            onSubmit={(event) => {
              event.preventDefault();
              setPageNumber(1);
              setQuery(search.trim());
            }}
          >
            <input value={search} onChange={(event) => setSearch(event.target.value)} placeholder="Search" aria-label="Search" className="h-10 rounded border border-neutral-300 px-3" />
            <select
              aria-label="Category"
              value={categoryId}
              onChange={(event) => {
                setCategoryId(event.target.value);
                setPageNumber(1);
              }}
              className="h-10 rounded border border-neutral-300 px-3"
            >
              <option value="">All categories</option>
              {categories.map((category) => (
                <option key={category.id} value={category.id}>{category.name}</option>
              ))}
            </select>
            <button className="h-10 bg-neutral-950 px-4 text-sm text-white" type="submit">Apply</button>
          </form>
        ) : null}
        <p className="py-4 text-sm">{page ? `${page.totalCount} Items` : " "}</p>
        {error ? <p className="a-problem">{error}</p> : null}
        {loading ? (
          <div className="grid grid-cols-2 gap-x-4 gap-y-8 md:grid-cols-3 lg:grid-cols-4">
            {Array.from({ length: 8 }, (_, index) => (
              <div key={index} className="animate-pulse">
                <div className="aspect-square bg-neutral-100" />
                <div className="mt-3 h-4 w-2/3 bg-neutral-100" />
              </div>
            ))}
          </div>
        ) : null}
        {!loading && items.length === 0 ? (
          <p className="a-empty">No pieces match this view. Publish one from Studio, or clear the filters.</p>
        ) : null}
        {!loading ? (
          <div className="grid grid-cols-2 gap-x-4 gap-y-10 md:grid-cols-3 lg:grid-cols-4">
            {items.map((product) => (
              <ProductCard key={product.id} product={product} />
            ))}
          </div>
        ) : null}
        {pageCount > 1 ? (
          <nav className="mt-10 flex items-center justify-center gap-2 text-sm" aria-label="Pages">
            {Array.from({ length: pageCount }, (_, index) => index + 1).map((number) => (
              <button
                key={number}
                type="button"
                onClick={() => setPageNumber(number)}
                className={number === pageNumber ? "h-9 min-w-9 border border-neutral-950" : "h-9 min-w-9 border border-transparent text-neutral-500"}
              >
                {number}
              </button>
            ))}
          </nav>
        ) : null}
      </section>
    </div>
  );
}

function ProductCard({ product }: { product: ProductListItem }) {
  return (
    <a href={`/shop/products/${product.id}`} className="group block">
      <div className="relative aspect-square bg-neutral-50">
        {product.primaryImageUrl ? (
          <img src={product.primaryImageUrl} alt={product.name} className="h-full w-full object-contain p-6 transition duration-300 group-hover:scale-105" />
        ) : (
          <div className="grid h-full place-items-center text-neutral-300">
            <RingMark />
          </div>
        )}
        <span className="absolute left-2 top-2 bg-red-700 px-1.5 py-0.5 text-[11px] font-semibold uppercase text-white">Sale</span>
      </div>
      <h2 className="mt-3 text-sm text-neutral-700">{product.name}</h2>
      <p className="mt-1 text-sm font-medium">{money(product.fromPrice, product.currency)}</p>
      {!product.inStock ? <p className="text-xs text-neutral-500">Out of stock</p> : null}
    </a>
  );
}

function RingMark() {
  return (
    <svg viewBox="0 0 120 120" className="h-24 w-24" aria-hidden="true">
      <circle cx="60" cy="72" r="26" fill="none" stroke="currentColor" strokeWidth="5" />
      <circle cx="60" cy="40" r="9" fill="none" stroke="currentColor" strokeWidth="4" />
    </svg>
  );
}
