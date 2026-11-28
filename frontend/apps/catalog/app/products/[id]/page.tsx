"use client";

import { useEffect, useState } from "react";
import { useParams } from "next/navigation";
import { addToCart, api, money, type ProductDetails } from "@atelier/ui";

export default function ProductPage() {
  const params = useParams<{ id: string }>();
  const [product, setProduct] = useState<ProductDetails | null>(null);
  const [variantId, setVariantId] = useState("");
  const [quantity, setQuantity] = useState(1);
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    api<ProductDetails>(`/api/v1/products/${params.id}`)
      .then((item) => {
        setProduct(item);
        const active = item.variants.find((variant) => variant.isActive) ?? item.variants[0];
        if (active) setVariantId(active.id);
      })
      .catch((reason: Error) => setError(reason.message));
  }, [params.id]);

  if (error) return <p className="a-problem mx-auto mt-10 max-w-3xl">{error}</p>;
  if (!product) return <p className="px-4 py-16 text-center text-sm text-neutral-500">Opening the piece…</p>;

  const variant = product.variants.find((item) => item.id === variantId) ?? product.variants[0];
  const image = product.images.find((item) => item.isPrimary) ?? product.images[0];

  return (
    <article className="mx-auto grid max-w-7xl gap-8 px-4 py-8 lg:grid-cols-2">
      <div className="relative aspect-square bg-neutral-50">
        {image ? <img src={image.url} alt={image.altText ?? product.name} className="h-full w-full object-contain p-10" /> : null}
        <span className="absolute left-4 top-4 bg-red-700 px-1.5 py-0.5 text-[11px] font-semibold uppercase text-white">Sale</span>
      </div>
      <div>
        <p className="text-xs text-neutral-500"><a href="/shop">Sale</a> / {product.name}</p>
        <h1 className="mt-3 font-serif text-4xl">{product.name}</h1>
        <p className="mt-4 text-lg">{variant ? money(variant.price, variant.currency) : "Unavailable"}</p>
        <p className="mt-4 max-w-md text-sm text-neutral-600">{product.description || "A piece from the house collection."}</p>
        <form
          className="mt-6 grid max-w-sm gap-4"
          onSubmit={(event) => {
            event.preventDefault();
            if (!variant) return;
            addToCart({
              variantId: variant.id,
              productId: product.id,
              productName: product.name,
              variantName: variant.name,
              sku: variant.sku,
              price: variant.price,
              currency: variant.currency,
              quantity,
              imageUrl: image?.url ?? null,
            });
            setMessage("Added to the bag.");
          }}
        >
          <label className="grid gap-1 text-sm">
            Variant
            <select className="h-11 border border-neutral-300 px-3" value={variant?.id ?? ""} onChange={(event) => setVariantId(event.target.value)}>
              {product.variants.map((item) => (
                <option key={item.id} value={item.id}>{item.name} · {item.sku}</option>
              ))}
            </select>
          </label>
          <label className="grid gap-1 text-sm">
            Quantity
            <input className="h-11 border border-neutral-300 px-3" type="number" min={1} value={quantity} onChange={(event) => setQuantity(Number(event.target.value))} />
          </label>
          <button className="h-12 bg-neutral-950 text-sm uppercase tracking-[0.14em] text-white disabled:opacity-50" type="submit" disabled={!variant || variant.inStock === false}>
            {variant && variant.inStock === false ? "Out of stock" : "Add to bag"}
          </button>
          {message ? <p className="text-sm">Added to the bag. <a className="underline" href="/orders">Review the bag</a></p> : null}
        </form>
      </div>
    </article>
  );
}
