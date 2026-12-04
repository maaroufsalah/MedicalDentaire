'use client';

import { PermissionGate } from '@/components/layout/permission-gate';
import { PosScreen } from '@/components/pos/pos-screen';

/**
 * Store till: product grid, ticket, payment, returns and ticket history on one full-screen page.
 * The server records order, delivery (FEFO lots), issued ticket or invoice and payments in one transaction.
 */
export default function PosPage() {
  return (
    <PermissionGate permission="Cash.Pos">
      <PosScreen />
    </PermissionGate>
  );
}
