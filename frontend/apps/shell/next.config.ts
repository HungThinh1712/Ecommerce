import type { NextConfig } from "next";

const api = process.env.API_URL || "http://localhost:8000";
const zones = [
  ["/shop", process.env.CATALOG_URL || "http://localhost:3001"],
  ["/account", process.env.ACCOUNT_URL || "http://localhost:3002"],
  ["/orders", process.env.ORDERING_URL || "http://localhost:3003"],
  ["/studio", process.env.STUDIO_URL || "http://localhost:3004"],
];

const nextConfig: NextConfig = {
  transpilePackages: ["@atelier/ui"],
  async rewrites() {
    const zoneRewrites = zones.flatMap(([path, destination]) => [
      { source: path, destination: `${destination}${path}` },
      { source: `${path}/:path*`, destination: `${destination}${path}/:path*` },
    ]);
    return {
      beforeFiles: [
        { source: "/api/:path*", destination: `${api}/api/:path*` },
        ...zoneRewrites,
      ],
    };
  },
};

export default nextConfig;
