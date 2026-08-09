import type { Config } from "tailwindcss";

const config: Config = {
  content: ["./src/**/*.{js,ts,jsx,tsx,mdx}"],
  theme: {
    extend: {
      colors: {
        brand: {
          50: "#f0faf9",
          100: "#d5f0ed",
          200: "#abe1db",
          300: "#74cbc4",
          400: "#42aea8",
          500: "#2a918c",
          600: "#1f7471",
          700: "#1b5d5b",
          800: "#194b4a",
          900: "#183f3e",
        },
      },
      fontFamily: {
        display: ["\"Pretendard Variable\"", "Pretendard", "\"Noto Sans KR\"", "system-ui", "sans-serif"],
        body: ["\"Pretendard Variable\"", "Pretendard", "\"Noto Sans KR\"", "system-ui", "sans-serif"],
      },
    },
  },
  plugins: [],
};

export default config;
