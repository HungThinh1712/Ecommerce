"use client";

import { useEffect, useState } from "react";
import { useParams } from "next/navigation";
import { api, money, Problem, readSession, type Order } from "@atelier/ui";

export default function OrderPage() {
  const params = useParams<{ id: string }>();
  const [order, setOrder] = useState<Order | null>(null);
  const [error, setError] = useState<unknown>(null);
  const [reason, setReason] = useState("");
  const roles = readSession()?.roles ?? [];
  const canConfirm = roles.includes("Admin") || roles.includes("InventoryManager");

  async function load() {
    const next = await api<Order>(`/api/v1/orders/${params.id}`);
    setOrder(next);
  }

  useEffect(() => {
    load().catch((problem) => setError(problem));
  }, [params.id]);

  if (!order && error) return <Problem error={error} />;
  if (!order) return <p className="a-empty">Finding the order…</p>;

  return (
    <section className="a-panel">
      <p className="a-kicker">Order</p>
      <h1 className="a-title">{order.status}</h1>
      <p className="a-lead">{money(order.total, order.currency)} · {new Date(order.createdAt).toLocaleString()}</p>
      <table className="a-table">
        <tbody>
          {order.lines.map((line) => (
            <tr key={line.variantId}>
              <td>{line.productName}<div className="a-meta">{line.sku}</div></td>
              <td>{line.quantity}</td>
              <td>{money(line.lineTotal, line.currency)}</td>
            </tr>
          ))}
        </tbody>
      </table>
      {error ? <Problem error={error} /> : null}
      {order.status === "Placed" ? (
        <form
          className="a-form"
          onSubmit={async (event) => {
            event.preventDefault();
            setError(null);
            try {
              setOrder(await api<Order>(`/api/v1/orders/${order.id}/cancel`, {
                method: "POST",
                body: JSON.stringify({ reason }),
              }));
            } catch (problem) {
              setError(problem);
            }
          }}
        >
          <label>
            Reason
            <input value={reason} onChange={(event) => setReason(event.target.value)} placeholder="Changed my mind" />
          </label>
          <button className="a-button-quiet" type="submit">Cancel order</button>
        </form>
      ) : null}
      {order.status === "Placed" && canConfirm ? (
        <button
          className="a-button"
          type="button"
          onClick={async () => {
            setError(null);
            try {
              setOrder(await api<Order>(`/api/v1/orders/${order.id}/confirm`, { method: "POST" }));
            } catch (problem) {
              setError(problem);
            }
          }}
        >
          Confirm and take payment
        </button>
      ) : null}
    </section>
  );
}
