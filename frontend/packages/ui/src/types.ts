export type ProblemBody = {
  title?: string;
  detail?: string;
  service?: string;
  code?: number;
  errors?: Record<string, string[]>;
};

export type Session = {
  accessToken: string;
  refreshToken: string;
  displayName: string;
  email: string;
  roles: string[];
};

export type TokenPair = {
  accessToken: string;
  accessTokenExpiresAt: string;
  refreshToken: string;
  refreshTokenExpiresAt: string;
};

export type CurrentUser = {
  id: string;
  email: string;
  displayName: string;
  roles: string[];
  permissions: string[];
};

export type Category = {
  id: string;
  name: string;
  slug: string;
  description: string | null;
  parentCategoryId: string | null;
  version: number;
};

export type ProductListItem = {
  id: string;
  name: string;
  slug: string;
  status: string;
  categoryId: string;
  fromPrice: number | null;
  currency: string | null;
  primaryImageUrl: string | null;
  inStock: boolean;
  version: number;
};

export type ProductPage = {
  items: ProductListItem[];
  page: number;
  pageSize: number;
  totalCount: number;
};

export type Variant = {
  id: string;
  sku: string;
  name: string;
  price: number;
  currency: string;
  isActive: boolean;
  inStock: boolean;
  availableQuantity: number | null;
};

export type ProductImage = {
  id: string;
  url: string;
  altText: string | null;
  sortOrder: number;
  isPrimary: boolean;
};

export type ProductDetails = {
  id: string;
  name: string;
  slug: string;
  description: string | null;
  status: string;
  categoryId: string;
  version: number;
  variants: Variant[];
  images: ProductImage[];
};

export type CartLine = {
  variantId: string;
  productId: string;
  productName: string;
  variantName: string;
  sku: string;
  price: number;
  currency: string;
  quantity: number;
  imageUrl: string | null;
};

export type OrderLine = {
  variantId: string;
  sku: string;
  productName: string;
  unitPrice: number;
  currency: string;
  quantity: number;
  lineTotal: number;
};

export type Order = {
  id: string;
  customerId: string;
  status: string;
  currency: string;
  total: number;
  failureReason: string | null;
  createdAt: string;
  lines: OrderLine[];
};

export type SalesTotal = {
  currency: string;
  orderCount: number;
  revenue: number;
  units: number;
};

export type InventoryRow = {
  productId: string;
  productName: string;
  status: string;
  sku: string;
  amount: number;
  currency: string;
  quantity: number;
  reservedQuantity: number;
};

export type WriteResult = {
  id: string;
  version: number;
};
