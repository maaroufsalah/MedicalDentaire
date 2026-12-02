'use client';

import { Camera, X } from 'lucide-react';
import { useTranslations } from 'next-intl';
import { useEffect, useRef, useState } from 'react';
import { Button } from '@/components/ui/button';
import { Dialog, DialogContent, DialogHeader, DialogTitle } from '@/components/ui/dialog';
import { interpretScan, type ScanResult } from '@/lib/scan/gs1';

const FORMATS = ['ean_13', 'ean_8', 'upc_a', 'code_128', 'data_matrix', 'qr_code'];

/**
 * Camera scanning for phones and tablets: the native BarcodeDetector when the browser has it,
 * otherwise the zxing-wasm based polyfill, loaded only when the camera is opened.
 */
export function CameraScanner({ onScan, label }: { onScan: (result: ScanResult) => void; label?: string }) {
  const t = useTranslations('scan');
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const video = useRef<HTMLVideoElement>(null);

  useEffect(() => {
    if (!open) return;
    let stream: MediaStream | null = null;
    let stopped = false;
    let lastCode = '';

    (async () => {
      try {
        type Detector = { detect: (source: HTMLVideoElement) => Promise<{ rawValue: string }[]> };
        const Native = (globalThis as unknown as { BarcodeDetector?: new (o: { formats: string[] }) => Detector }).BarcodeDetector;
        const Ctor = Native ?? (await import('barcode-detector/ponyfill')).BarcodeDetector as unknown as new (o: { formats: string[] }) => Detector;
        const detector = new Ctor({ formats: FORMATS });
        stream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
        if (!video.current) return;
        video.current.srcObject = stream;
        await video.current.play();
        const tick = async () => {
          if (stopped || !video.current) return;
          try {
            const [hit] = await detector.detect(video.current);
            if (hit && hit.rawValue !== lastCode) {
              lastCode = hit.rawValue;
              onScan(interpretScan(hit.rawValue));
              setTimeout(() => (lastCode = ''), 1500);
            }
          } catch {
            /* frame not ready */
          }
          requestAnimationFrame(tick);
        };
        requestAnimationFrame(tick);
      } catch {
        setError(t('cameraError'));
      }
    })();

    return () => {
      stopped = true;
      stream?.getTracks().forEach((track) => track.stop());
    };
  }, [open, onScan, t]);

  return (
    <>
      <Button type="button" variant="outline" size="sm" onClick={() => { setError(null); setOpen(true); }}>
        <Camera className="size-4" />
        {label ?? t('camera')}
      </Button>
      <Dialog open={open} onOpenChange={setOpen}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader><DialogTitle>{t('camera')}</DialogTitle></DialogHeader>
          {error ? (
            <p className="text-destructive text-sm">{error}</p>
          ) : (
            <div className="relative overflow-hidden rounded-lg bg-muted">
              <video ref={video} className="aspect-video w-full object-cover" muted playsInline />
              <div className="border-brand pointer-events-none absolute inset-x-8 top-1/2 h-0.5 -translate-y-1/2 border-t-2" />
            </div>
          )}
          <Button variant="outline" onClick={() => setOpen(false)}><X className="size-4" />{t('close')}</Button>
        </DialogContent>
      </Dialog>
    </>
  );
}
