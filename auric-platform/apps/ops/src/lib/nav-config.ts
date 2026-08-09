import type { Messages } from "@/lib/i18n";

export type NavItem = {
  href: string;
  labelKey: keyof Messages["nav"];
  children?: NavItem[];
};

export const navItems: NavItem[] = [
  { href: "/dashboard/", labelKey: "dashboard" },
  { href: "/dashboard/organizations/", labelKey: "organizations" },
  { href: "/dashboard/merchants/", labelKey: "merchants" },
  { href: "/dashboard/billing/", labelKey: "billing" },
  { href: "/dashboard/ai/", labelKey: "ai" },
  {
    href: "/dashboard/hq-policy/",
    labelKey: "hqPolicy",
    children: [
      { href: "/dashboard/hq-policy/access/", labelKey: "hqAccess" },
      { href: "/dashboard/hq-policy/org-columns/", labelKey: "hqOrgColumns" },
      { href: "/dashboard/hq-policy/commission/", labelKey: "hqCommission" },
      { href: "/dashboard/hq-policy/platform/", labelKey: "hqPlatform" },
      { href: "/dashboard/hq-policy/ops/", labelKey: "hqOps" },
    ],
  },
  { href: "/dashboard/users/", labelKey: "users" },
];

export const pg = {
  frame: "pg-frame",
  frameHead: "pg-frame-head",
  frameTitle: "pg-frame-title",
  framePath: "pg-frame-path",
  frameBody: "pg-frame-body",
  card: "pg-card",
  cardHead: "pg-card-head",
  cardBody: "pg-card-body",
  btn: "pg-btn",
  btnPrimary: "pg-btn pg-btn-primary",
  input: "pg-input",
  table: "pg-table",
  sidebar: "pg-sidebar",
  navItem: "pg-nav-item",
  navActive: "pg-nav-item pg-nav-item-active",
  navIdle: "pg-nav-item pg-nav-item-idle",
};
