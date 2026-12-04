import { Suspense } from 'react';

/** The till runs full screen: no ERP sidebar or header, only its own compact bar. */
export default function PosLayout({ children }: { children: React.ReactNode }) {
  return <Suspense>{children}</Suspense>;
}
