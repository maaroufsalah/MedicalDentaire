import {
  Globe,
  Inbox,
  ArrowLeftRight, Barcode, BellRing, Mail, BookOpenCheck, Boxes, Building2, CalendarClock, ClipboardCheck, ClipboardList, Container, FileText, FolderTree, Gauge, HandCoins, History,
  Landmark, LayoutDashboard, type LucideIcon, Navigation, Package, PackageCheck, PackageMinus, Percent, Receipt, ReceiptText,
  Route, RotateCcw, Scale, ScanLine, Settings, ShieldCheck, Stamp, Hourglass, Calculator, BookText, ShoppingCart, Siren, Store, Tags, Truck, Undo2, Users, Wallet, Warehouse,
} from 'lucide-react';

export type NavItem = { key: string; href: string; icon: LucideIcon; permission?: string };
export type NavSection = { key: string; items: NavItem[] };

/** Sidebar structure. Labels come from messages `nav.<key>`; items are hidden without their permission. */
export const navigation: NavSection[] = [
  { key: 'overview', items: [{ key: 'dashboard', href: '/dashboard', icon: LayoutDashboard, permission: 'Dashboard.View' }] },
  {
    key: 'catalog',
    items: [
      { key: 'products', href: '/catalog/products', icon: Package, permission: 'Catalog.View' },
      { key: 'categories', href: '/catalog/categories', icon: FolderTree, permission: 'Catalog.View' },
      { key: 'brands', href: '/catalog/brands', icon: Tags, permission: 'Catalog.View' },
      { key: 'priceLists', href: '/catalog/price-lists', icon: Percent, permission: 'Catalog.View' },
      { key: 'labels', href: '/catalog/labels', icon: Barcode, permission: 'Catalog.PrintLabels' },
    ],
  },
  {
    key: 'partners',
    items: [
      { key: 'customers', href: '/partners/customers', icon: Users, permission: 'Partners.View' },
      { key: 'suppliers', href: '/partners/suppliers', icon: Building2, permission: 'Partners.View' },
    ],
  },
  {
    key: 'stock',
    items: [
      { key: 'stockLevels', href: '/stock/levels', icon: Boxes, permission: 'Stock.View' },
      { key: 'movements', href: '/stock/movements', icon: History, permission: 'Stock.View' },
      { key: 'adjustments', href: '/stock/adjustments', icon: PackageMinus, permission: 'Stock.Adjust' },
      { key: 'transfers', href: '/stock/transfers', icon: ArrowLeftRight, permission: 'Stock.Transfer' },
      { key: 'inventory', href: '/stock/inventory', icon: ClipboardCheck, permission: 'Stock.Count' },
      { key: 'alerts', href: '/stock/alerts', icon: Siren, permission: 'Stock.View' },
      { key: 'recall', href: '/stock/recall', icon: ScanLine, permission: 'Stock.Recall' },
      { key: 'warehouses', href: '/stock/warehouses', icon: Warehouse, permission: 'Stock.View' },
    ],
  },
  {
    key: 'purchasing',
    items: [
      { key: 'purchaseOrders', href: '/purchasing/orders', icon: ClipboardList, permission: 'Purchasing.View' },
      { key: 'receipts', href: '/purchasing/receipts', icon: PackageCheck, permission: 'Purchasing.View' },
      { key: 'supplierInvoices', href: '/purchasing/invoices', icon: ReceiptText, permission: 'Purchasing.View' },
      { key: 'supplierReturns', href: '/purchasing/returns', icon: Undo2, permission: 'Purchasing.View' },
      { key: 'supplierCreditNotes', href: '/purchasing/credit-notes', icon: RotateCcw, permission: 'Purchasing.View' },
      { key: 'priceVariances', href: '/purchasing/price-variances', icon: Scale, permission: 'Purchasing.View' },
    ],
  },
  {
    key: 'sales',
    items: [
      { key: 'quotes', href: '/sales/quotes', icon: FileText, permission: 'Sales.View' },
      { key: 'salesOrders', href: '/sales/orders', icon: ShoppingCart, permission: 'Sales.View' },
      { key: 'deliveries', href: '/sales/deliveries', icon: Truck, permission: 'Sales.View' },
      { key: 'invoices', href: '/sales/invoices', icon: Receipt, permission: 'Sales.View' },
      { key: 'creditNotes', href: '/sales/credit-notes', icon: RotateCcw, permission: 'Sales.View' },
      { key: 'dunning', href: '/sales/dunning', icon: BellRing, permission: 'Sales.Dunning' },
      { key: 'contactRequests', href: '/sales/contact-requests', icon: Inbox, permission: 'ContactRequests.View' },
    ],
  },
  {
    key: 'deliveries',
    items: [
      { key: 'shipments', href: '/deliveries/shipments', icon: Truck, permission: 'Deliveries.View' },
      { key: 'routes', href: '/deliveries/routes', icon: Route, permission: 'Deliveries.View' },
      { key: 'myRoute', href: '/deliveries/my-route', icon: Navigation, permission: 'Deliveries.Drive' },
      { key: 'remittances', href: '/deliveries/remittances', icon: HandCoins, permission: 'Deliveries.View' },
      { key: 'carriers', href: '/deliveries/carriers', icon: Container, permission: 'Deliveries.View' },
    ],
  },
  {
    key: 'cash',
    items: [
      { key: 'pos', href: '/cash/pos', icon: Store, permission: 'Cash.Pos' },
      { key: 'tickets', href: '/cash/tickets', icon: ReceiptText, permission: 'Cash.Pos' },
      { key: 'cashSessions', href: '/cash/sessions', icon: Landmark, permission: 'Cash.View' },
      { key: 'payments', href: '/cash/payments', icon: Wallet, permission: 'Payments.View' },
    ],
  },
  {
    key: 'accounting',
    items: [
      { key: 'journals', href: '/accounting/journals', icon: BookText, permission: 'Accounting.View' },
      { key: 'vat', href: '/accounting/vat', icon: Calculator, permission: 'Accounting.View' },
      { key: 'agedBalance', href: '/accounting/aged-balance', icon: Hourglass, permission: 'Accounting.View' },
      { key: 'latePayments', href: '/accounting/late-payments', icon: CalendarClock, permission: 'Accounting.View' },
      { key: 'stampDuty', href: '/accounting/stamp-duty', icon: Stamp, permission: 'Accounting.View' },
    ],
  },
  {
    key: 'settings',
    items: [
      { key: 'company', href: '/settings/company', icon: Settings, permission: 'Settings.View' },
      { key: 'showcase', href: '/settings/showcase', icon: Globe, permission: 'Showcase.Manage' },
      { key: 'taxes', href: '/settings/taxes', icon: Gauge, permission: 'Settings.View' },
      { key: 'accountingSettings', href: '/settings/accounting', icon: BookOpenCheck, permission: 'Settings.View' },
      { key: 'emailSettings', href: '/settings/email', icon: Mail, permission: 'Settings.View' },
      { key: 'posSettings', href: '/settings/pos', icon: Store, permission: 'Settings.View' },
      { key: 'users', href: '/settings/users', icon: ShieldCheck, permission: 'Users.View' },
      { key: 'audit', href: '/settings/activity', icon: History, permission: 'Audit.View' },
    ],
  },
];
