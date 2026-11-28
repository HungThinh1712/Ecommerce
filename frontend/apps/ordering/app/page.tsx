"use client";

import { useSyncExternalStore, useState } from "react";
import { useRouter } from "next/navigation";
import { api, clearCart, money, Problem, readCart, readSession, setCartQuantity, subscribeCart, type Order } from "@atelier/ui";

export default function BagPage() {
  const router = useRouter();
  const lines = useSyncExternalStore(subscribeCart, readCart, () => []);
  const [error, setError] = useState<unknown>(null);
  const [pending, setPending] = useState(false);
  const currency = lines[0]?.currency ?? "USD";
  const total = lines.reduce((sum, line) => sum + line.price * line.quantity, 0);

  return (
    <section>
      <p className="a-kicker">Bag</p>
      <h1 className="a-title">Ready to leave.</h1>
      {lines.length === 0 ? <p className="a-empty">The bag is empty. <a href="/shop">Return to the collection</a></p> : null}
      {lines.length > 0 ? (
        <div className="a-panel">
          <table className="a-table">
            <tbody>
              {lines.map((line) => (
                <tr key={line.variantId}>
                  <td>
                    <strong>{line.productName}</strong>
                    <div className="a-meta">{line.variantName} · {line.sku}</div>
                  </td>
                  <td>{money(line.price, line.currency)}</td>
                  <td>
                    <input
                      type="number"
                      min={1}
                      value={line.quantity}
                      aria-label={`Quantity for ${line.productName}`}
                      onChange={(event) => setCartQuantity(line.variantId, Number(event.target.value))}
                    />
                  </td>
                  <td><button className="a-button-quiet" type="button" onClick={() => setCartQuantity(line.variantId, 0)}>Remove</button></td>
                </tr>
              ))}
            </tbody>
          </table>
          <p>Estimated total {money(total, currency)}</p>
          {error ? <Problem error={error} /> : null}
          <button
            className="a-button"
            type="button"
            disabled={pending}
            onClick={async () => {
              if (!readSession()) {
                window.location.href = "/account";
                return;
              }
              setPending(true);
              setError(null);
              try {
                const order = await api<Order>("/api/v1/orders", {
                  method: "POST",
                  body: JSON.stringify({
                    lines: lines.map((line) => ({ variantId: line.variantId, quantity: line.quantity })),
                  }),
                });
                clearCart();
                router.push(`/${order.id}`);
              } catch (reason) {
                setError(reason);
              } finally {
                setPending(false);
              }
            }}
          >
            Place order
          </button>
        </div>
      ) : null}
    </section>
  );
}
