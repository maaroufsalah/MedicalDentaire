'use client';

import { useQuery } from '@tanstack/react-query';
import { api } from '@/lib/api-client';

export type LocationDto = { id: string; code: string; name: string | null; kind: 'Storage' | 'Receiving' | 'Quarantine' | 'Shipping'; isDefault: boolean };
export type WarehouseDto = { id: string; code: string; name: string; address: string | null; isDefault: boolean; locations: LocationDto[] };

export function useWarehouses() {
  const query = useQuery({ queryKey: ['/stock/warehouses'], queryFn: () => api.get<WarehouseDto[]>('/stock/warehouses'), staleTime: 5 * 60_000 });
  const warehouses = query.data ?? [];
  const location = (id?: string | null) => warehouses.flatMap((w) => w.locations.map((l) => ({ ...l, warehouse: w }))).find((l) => l.id === id);
  const byId = (id?: string | null) => warehouses.find((w) => w.id === id);
  const defaultWarehouse = warehouses.find((w) => w.isDefault) ?? warehouses[0];
  return { ...query, warehouses, location, byId, defaultWarehouse };
}

export type StockDetail = { levelId: string; warehouseId: string; warehouse: string; locationId: string; location: string; lotId: string | null; lotNumber: string | null; expiryDate: string | null; onHand: number; reserved: number };
