import type { NextConfig } from "next";

const api = process.env.API_URL || "http://localhost:8000";

const nextConfig: NextConfig = {
  basePath: "/account",
  transpilePackages: ["@atelier/ui"],
  async rewrites() {
    return {
      beforeFiles: [{ source: "/api/:path*", destination: `${api}/api/:path*`, basePath: false }],
    };
  },
};

export default nextConfig;
