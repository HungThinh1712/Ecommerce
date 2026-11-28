"use client";

import { useEffect, useState } from "react";
import { api, money, Problem, readSession, type InventoryRow, type SalesTotal, type WriteResult } from "@atelier/ui";

export default function StudioPage() {
  const [signedIn, setSignedIn] = useState(false);
  const [name, setName] = useState("Signet ring");
  const [price, setPrice] = useState("240");
  const [quantity, setQuantity] = useState("4");
  const [message, setMessage] = useState("");
  const [error, setError] = useState<unknown>(null);
  const [pending, setPending] = useState(false);
  const [sales, setSales] = useState<SalesTotal[]>([]);
  const [inventory, setInventory] = useState<InventoryRow[]>([]);

  useEffect(() => {
    setSignedIn(Boolean(readSession()));
    const from = new Date();
    from.setDate(from.getDate() - 30);
    const to = new Date();
    to.setDate(to.getDate() + 1);
    const salesPath = `/api/v1/reports/sales?from=${from.toISOString()}&to=${to.toISOString()}`;
    api<SalesTotal[]>(salesPath).then(setSales).catch(() => setSales([]));
    api<InventoryRow[]>("/api/v1/reports/inventory").then(setInventory).catch(() => setInventory([]));
  }, [message]);

  return (
    <section className="a-split">
      <div>
        <p className="a-kicker">Studio</p>
        <h1 className="a-title">Put a piece on the floor.</h1>
        <p className="a-lead">This creates a category, a draft product, and then publishes it. Staff credentials are required.</p>
        {!signedIn ? <p><a href="/account">Sign in</a> before publishing.</p> : null}
        <form
          className="a-form"
          onSubmit={async (event) => {
            event.preventDefault();
            setPending(true);
            setError(null);
            setMessage("");
            const stamp = Date.now().toString(36);
            const slug = `${name.toLowerCase().replace(/[^a-z0-9]+/g, "-").replace(/^-|-$/g, "")}-${stamp}`;
            try {
              const category = await api<WriteResult>("/api/v1/categories", {
                method: "POST",
                body: JSON.stringify({
                  name: `${name} room`,
                  slug: `room-${stamp}`,
                  description: "Created from the studio.",
                  parentCategoryId: null,
                }),
              });
              const product = await api<WriteResult>("/api/v1/products", {
                method: "POST",
                body: JSON.stringify({
                  name,
                  slug,
                  description: "A published piece from the studio.",
                  metadataJson: null,
                  categoryId: category.id,
                  variants: [{
                    sku: `LM${stamp}`.slice(0, 12).toUpperCase(),
                    name: "Standard",
                    price: Number(price),
                    currency: "USD",
                    quantity: Number(quantity),
                  }],
                  images: [],
                  attributes: [],
                }),
              });
              await api(`/api/v1/products/${product.id}/status`, {
                method: "PATCH",
                headers: { "If-Match": `"${product.version}"` },
                body: JSON.stringify({ status: "Active" }),
              });
              setMessage(product.id);
            } catch (problem) {
              setError(problem);
            } finally {
              setPending(false);
            }
          }}
        >
          <label>
            Piece name
            <input value={name} onChange={(event) => setName(event.target.value)} required />
          </label>
          <label>
            Price (USD)
            <input value={price} onChange={(event) => setPrice(event.target.value)} required />
          </label>
          <label>
            Quantity
            <input value={quantity} onChange={(event) => setQuantity(event.target.value)} required />
          </label>
          {error ? <Problem error={error} /> : null}
          {message ? <p>Published. <a href={`/shop/products/${message}`}>View the piece</a></p> : null}
          <button className="a-button" type="submit" disabled={pending || !signedIn}>Publish</button>
        </form>
      </div>
      <div className="a-panel">
        <p className="a-kicker">Reports</p>
        <h2>Last 30 days</h2>
        {sales.length === 0 ? <p className="a-meta">No sales in this window.</p> : null}
        <table className="a-table">
          <tbody>
            {sales.map((row) => (
              <tr key={row.currency}>
                <td>{row.currency}</td>
                <td>{row.orderCount} orders</td>
                <td>{money(row.revenue, row.currency)}</td>
              </tr>
            ))}
          </tbody>
        </table>
        <h2>Inventory</h2>
        {inventory.length === 0 ? <p className="a-meta">No stock rows yet.</p> : null}
        <table className="a-table">
          <tbody>
            {inventory.map((row) => (
              <tr key={`${row.productId}-${row.sku}`}>
                <td>{row.productName}<div className="a-meta">{row.sku}</div></td>
                <td>{row.quantity} on hand</td>
                <td>{row.reservedQuantity} reserved</td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
    </section>
  );
}
