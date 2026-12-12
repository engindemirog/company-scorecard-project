import js from "@eslint/js";
import globals from "globals";
import reactHooks from "eslint-plugin-react-hooks";
import tseslint from "typescript-eslint";

const features = ["auth", "karne", "teklif-hatti", "isler", "giderler", "hedefler", "ice-aktarim", "ayarlar"];

export default tseslint.config(
  { ignores: ["dist", "node_modules", "coverage"] },
  js.configs.recommended,
  ...tseslint.configs.strict,
  {
    files: ["**/*.{ts,tsx}"],
    languageOptions: { globals: { ...globals.browser } },
    plugins: { "react-hooks": reactHooks },
    rules: {
      ...reactHooks.configs.recommended.rules,
      // docs/security.md: dangerouslySetInnerHTML yasak.
      "no-restricted-syntax": [
        "error",
        {
          selector: "JSXAttribute[name.name='dangerouslySetInnerHTML']",
          message: "dangerouslySetInnerHTML yasaktır (docs/security.md).",
        },
      ],
    },
  },
  // F-6: bir özellik klasörü başka bir özellik klasörünü import etmez; API yalnız shared/api üzerinden.
  ...features.map((feature) => ({
    files: [`src/features/${feature}/**/*.{ts,tsx}`],
    rules: {
      "no-restricted-imports": [
        "error",
        {
          patterns: [
            {
              regex: `(^|/)(${features.filter((f) => f !== feature).join("|")})(/|$)`,
              message: "F-6: özellik klasörleri birbirini import edemez; ortak parça src/shared'e taşınır.",
            },
          ],
        },
      ],
    },
  })),
  {
    files: ["src/**/*.{ts,tsx}"],
    ignores: ["src/shared/api/**", "src/test/**", "src/**/*.test.{ts,tsx}"],
    rules: {
      "no-restricted-globals": [
        "error",
        { name: "fetch", message: "F-6: API'ye yalnız src/shared/api üzerinden erişilir." },
      ],
    },
  },
);
