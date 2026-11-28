import type { CartLine } from "./types";

const KEY = "maison-lumen-cart";
const EVENT = "maison-cart";
const emptyCart: CartLine[] = [];
let cachedRaw: string | null = null;
let cachedCart: CartLine[] = emptyCart;

export function readCart(): CartLine[] {
  if (typeof window === "undefined") return emptyCart;
  const raw = window.localStorage.getItem(KEY);
  if (raw === cachedRaw) return cachedCart;
  cachedRaw = raw;
  if (!raw) {
    cachedCart = emptyCart;
    return cachedCart;
  }
  try {
    const parsed = JSON.parse(raw) as CartLine[];
    cachedCart = Array.isArray(parsed) ? parsed : emptyCart;
  } catch {
    cachedCart = emptyCart;
  }
  return cachedCart;
}

export function writeCart(lines: CartLine[]) {
  window.localStorage.setItem(KEY, JSON.stringify(lines));
  window.dispatchEvent(new Event(EVENT));
}

export function addToCart(line: CartLine) {
  const lines = readCart();
  const existing = lines.find((item) => item.variantId === line.variantId);
  if (existing) existing.quantity += line.quantity;
  else lines.push(line);
  writeCart(lines);
}

export function setCartQuantity(variantId: string, quantity: number) {
  const lines = readCart()
    .map((line) => (line.variantId === variantId ? { ...line, quantity } : line))
    .filter((line) => line.quantity > 0);
  writeCart(lines);
}

export function clearCart() {
  writeCart([]);
}

export function cartCount() {
  return readCart().reduce((total, line) => total + line.quantity, 0);
}

export function subscribeCart(onStoreChange: () => void) {
  const notify = () => onStoreChange();
  window.addEventListener(EVENT, notify);
  window.addEventListener("storage", notify);
  return () => {
    window.removeEventListener(EVENT, notify);
    window.removeEventListener("storage", notify);
  };
}
