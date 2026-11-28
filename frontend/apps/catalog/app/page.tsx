import { Suspense } from "react";
import { Collection } from "./collection";

export default function CollectionPage() {
  return (
    <Suspense fallback={<p className="px-4 py-16 text-center text-sm text-neutral-500">Loading the sale…</p>}>
      <Collection />
    </Suspense>
  );
}
