import {
  ArrowUpRight, Award, Box, Clock, CreditCard, FileText, Headset, Mail, MapPin, MessageCircle, MessagesSquare, Phone, ScanBarcode,
  ShieldCheck, Truck, Warehouse, type LucideIcon,
} from 'lucide-react';
import { useFormatter, useLocale, useTranslations } from 'next-intl';
import { Fragment } from 'react';
import { cn } from '@/lib/utils';
import { BrandMark } from './brand-mark';
import { ContactForm } from './contact-form';
import { type NavItem, SiteHeader } from './site-header';
import {
  type PublicBranding, type PublicCatalog, type PublicCompany, type PublicProduct, type PublicService, type SectionKey, type ShowcaseContent,
  SECTION_ANCHORS, pick, pickPair, publicFileUrl,
} from './types';

const ICONS: Record<string, LucideIcon> = {
  truck: Truck, advice: MessagesSquare, quote: FileText, traceability: ScanBarcode, support: Headset, warehouse: Warehouse,
  shield: ShieldCheck, clock: Clock, box: Box, award: Award, map: MapPin, card: CreditCard,
};

type Props = {
  branding: PublicBranding;
  company: PublicCompany;
  content: ShowcaseContent;
  /** Categories marked visible and featured products of the real catalogue (never typed into the site content). */
  catalog?: PublicCatalog | null;
  /** Visible services, already ordered by the API. */
  services?: PublicService[] | null;
  signedIn: boolean;
  /** Admin preview: links stay on the preview, the form does not send. */
  preview?: boolean;
};

/**
 * Public homepage of a tenant. Pure rendering of the API data (no fetch), so the server page and the admin
 * preview share it. Sections appear in the order and with the switches chosen in « Paramètres → Site vitrine ».
 */
export function SiteView({ branding, company, content, catalog, services, signedIn, preview = false }: Props) {
  const t = useTranslations('site');
  const locale = useLocale();
  const L = (text: Parameters<typeof pick>[0]) => pick(text, locale);
  const P = (fr: string | null | undefined, ar: string | null | undefined) => pickPair(fr, ar, locale);
  const cat: PublicCatalog = { categories: catalog?.categories ?? [], featured: catalog?.featured ?? [], showPrices: catalog?.showPrices ?? false };
  const serviceList = services ?? [];
  const enabled = content.sections.filter((s) => s.enabled && hasContent(s.key, content, cat, serviceList)).map((s) => s.key);

  const navLabels: Partial<Record<SectionKey, string>> = { products: t('nav.products'), services: t('nav.services'), about: t('nav.about'), contact: t('nav.contact') };
  const nav: NavItem[] = enabled.filter((k) => navLabels[k]).map((k) => ({ anchor: SECTION_ANCHORS[k], label: navLabels[k]! }));

  const sections: Record<SectionKey, () => React.ReactNode> = {
    hero: () => <Hero content={content} L={L} hasProducts={enabled.includes('products')} hasContact={enabled.includes('contact')} />,
    products: () => <Products content={content} catalog={cat} L={L} P={P} />,
    services: () => <Services content={content} services={serviceList} L={L} P={P} />,
    why: () => <Why content={content} L={L} />,
    brands: () => <Brands content={content} L={L} />,
    about: () => <About content={content} L={L} />,
    contact: () => <Contact content={content} L={L} preview={preview} />,
  };

  return (
    <div className="site-theme bg-background text-foreground min-h-dvh" style={branding.color ? ({ '--tenant': branding.color } as React.CSSProperties) : undefined}>
      <a href="#main" className="bg-primary text-primary-foreground sr-only z-50 rounded-md px-4 py-2 focus:not-sr-only focus:fixed focus:start-4 focus:top-4">{t('skip')}</a>
      <SiteHeader branding={branding} nav={nav} signedIn={signedIn} preview={preview} />
      <main id="main">
        {!enabled.includes('hero') && <span id="top" />}
        {enabled.map((key) => <Fragment key={key}>{sections[key]()}</Fragment>)}
      </main>
      <Footer branding={branding} company={company} content={content} />
    </div>
  );
}

/** A switched-on section with nothing to show is skipped rather than rendered empty. */
function hasContent(key: SectionKey, c: ShowcaseContent, catalog: PublicCatalog, services: PublicService[]) {
  switch (key) {
    case 'products': return catalog.categories.length > 0 || catalog.featured.length > 0 || !!c.shopUrl;
    case 'services': return services.length > 0;
    case 'why': return c.figures.length > 0;
    case 'brands': return c.brandItems.length > 0;
    case 'about': return !!(c.about.text.fr || c.about.text.ar);
    default: return true;
  }
}

type L = (text: Parameters<typeof pick>[0]) => string;
/** French / Arabic pair of a catalogue record in the visitor's language. */
type P = (fr: string | null | undefined, ar: string | null | undefined) => string;

/** Real photo when uploaded, otherwise a neutral, quiet frame of the same size (never a stock illustration). */
function ImageSlot({ id, alt, className, priority = false }: { id?: string | null; alt: string; className?: string; priority?: boolean }) {
  if (!id) return <div aria-hidden className={cn('site-placeholder', className)} />;
  return (
    // eslint-disable-next-line @next/next/no-img-element -- public tenant photo served by the API with long-lived cache headers
    <img src={publicFileUrl(id)} alt={alt} className={cn('object-cover', className)} loading={priority ? 'eager' : 'lazy'} decoding="async"
      fetchPriority={priority ? 'high' : 'auto'} />
  );
}

function SectionHeading({ eyebrow, title, text, aside }: { eyebrow?: string; title: string; text?: string; aside?: React.ReactNode }) {
  return (
    <div className="mb-10 flex flex-col gap-6 md:mb-14 md:flex-row md:items-end md:justify-between">
      <div className="max-w-2xl">
        {eyebrow && <p className="text-primary mb-3 text-sm font-medium">{eyebrow}</p>}
        <h2 className="text-3xl font-semibold tracking-tight text-balance md:text-4xl">{title}</h2>
        {text && <p className="text-muted-foreground mt-4 text-lg leading-relaxed text-pretty">{text}</p>}
      </div>
      {aside}
    </div>
  );
}

function Hero({ content, L, hasProducts, hasContact }: { content: ShowcaseContent; L: L; hasProducts: boolean; hasContact: boolean }) {
  const h = content.hero;
  return (
    <section id="top" className="site-anchor">
      <div className="site-container grid items-center gap-10 py-14 md:py-20 lg:grid-cols-[1.05fr_1fr] lg:gap-16 lg:py-24">
        <div className="site-reveal">
          <h1 className="text-4xl leading-[1.08] font-semibold tracking-tight text-balance sm:text-5xl lg:text-[3.5rem]">{L(h.title)}</h1>
          {L(h.text) && <p className="text-muted-foreground mt-6 max-w-xl text-lg leading-relaxed text-pretty md:text-xl">{L(h.text)}</p>}
          <div className="mt-9 flex flex-wrap gap-3">
            {hasContact && L(h.primaryCta) && (
              <a href="#contact" className="bg-primary text-primary-foreground hover:bg-primary-hover focus-visible:outline-ring inline-flex h-12 items-center rounded-md px-6 text-base font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2">
                {L(h.primaryCta)}
              </a>
            )}
            {hasProducts && L(h.secondaryCta) && (
              <a href="#products" className="hover:bg-muted focus-visible:outline-ring inline-flex h-12 items-center rounded-md border px-6 text-base font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2">
                {L(h.secondaryCta)}
              </a>
            )}
          </div>
        </div>
        <ImageSlot id={h.imageId} alt={L(h.title)} priority className="aspect-[4/3] w-full rounded-2xl lg:aspect-[5/6]" />
      </div>
    </section>
  );
}

function Products({ content, catalog, L, P }: { content: ShowcaseContent; catalog: PublicCatalog; L: L; P: P }) {
  const t = useTranslations('site');
  const shop = content.shopUrl ? (
    <a href={content.shopUrl} target="_blank" rel="noopener" className="text-primary hover:text-primary-hover focus-visible:outline-ring inline-flex items-center gap-1.5 rounded text-sm font-medium focus-visible:outline-2 focus-visible:outline-offset-4">
      {t('shop')}<ArrowUpRight className="size-4 rtl:-scale-x-100" aria-hidden />
    </a>
  ) : undefined;
  return (
    <section id="products" className="site-anchor border-t">
      <div className="site-container py-20 md:py-28">
        <SectionHeading title={L(content.products.title)} text={L(content.products.text)} aside={shop} />
        {catalog.categories.length > 0 && (
          <ul className="grid gap-x-6 gap-y-10 sm:grid-cols-2 lg:grid-cols-3">
            {catalog.categories.map((c) => (
              <li key={c.id} className="site-reveal group">
                <ImageSlot id={c.imageId} alt={P(c.name, c.nameAr)} className="aspect-[4/3] w-full rounded-xl" />
                <h3 className="mt-5 text-lg font-semibold tracking-tight">{P(c.name, c.nameAr)}</h3>
                {P(c.description, c.descriptionAr) && <p className="text-muted-foreground mt-1.5 leading-relaxed">{P(c.description, c.descriptionAr)}</p>}
              </li>
            ))}
          </ul>
        )}
        {catalog.featured.length > 0 && (
          <div className={cn(catalog.categories.length > 0 && 'mt-20')}>
            <h3 className="mb-8 text-xl font-semibold tracking-tight">{t('featured')}</h3>
            <ul className="grid grid-cols-2 gap-x-5 gap-y-8 md:grid-cols-3 lg:grid-cols-4">
              {catalog.featured.map((p) => <ProductCard key={p.id} product={p} showPrice={catalog.showPrices} P={P} />)}
            </ul>
          </div>
        )}
      </div>
    </section>
  );
}

function ProductCard({ product, showPrice, P }: { product: PublicProduct; showPrice: boolean; P: P }) {
  const t = useTranslations('site');
  const format = useFormatter();
  const name = P(product.name, product.nameAr);
  // Western digits in every language, like every other figure of the site.
  const price = showPrice && product.priceTtc != null
    ? format.number(product.priceTtc, { minimumFractionDigits: 2, maximumFractionDigits: 2, numberingSystem: 'latn' })
    : null;
  return (
    <li className="site-reveal">
      <ImageSlot id={product.imageId} alt={name} className="aspect-square w-full rounded-xl" />
      {product.categoryName && <p className="text-muted-foreground mt-4 text-xs">{product.categoryName}</p>}
      <h4 className={cn('font-medium leading-snug', product.categoryName ? 'mt-1' : 'mt-4')}>{name}</h4>
      {price && <p className="text-primary mt-1.5 text-sm font-medium">{t('fromPrice', { price })}</p>}
    </li>
  );
}

function ServiceRow({ item, P }: { item: PublicService; P: P }) {
  const Icon = (item.icon && ICONS[item.icon]) || Box;
  const text = P(item.description, item.descriptionAr);
  return (
    <li className="site-reveal flex gap-5 border-t py-7 first:border-t-0 first:pt-0">
      <span aria-hidden className="bg-primary-subtle text-primary grid size-11 shrink-0 place-items-center rounded-lg"><Icon className="size-5" strokeWidth={1.75} /></span>
      <div>
        <h3 className="text-lg font-semibold tracking-tight">{P(item.title, item.titleAr)}</h3>
        {text && <p className="text-muted-foreground mt-1.5 leading-relaxed">{text}</p>}
      </div>
    </li>
  );
}

function Services({ content, services, L, P }: { content: ShowcaseContent; services: PublicService[]; L: L; P: P }) {
  return (
    <section id="services" className="site-anchor bg-muted/50 border-t">
      <div className="site-container grid gap-12 py-20 md:py-28 lg:grid-cols-[1fr_1.4fr] lg:gap-20">
        <div className="lg:sticky lg:top-28 lg:self-start">
          <SectionHeading title={L(content.services.title)} text={L(content.services.text)} />
        </div>
        <ul>{services.map((s) => <ServiceRow key={s.id} item={s} P={P} />)}</ul>
      </div>
    </section>
  );
}

function Why({ content, L }: { content: ShowcaseContent; L: L }) {
  return (
    <section id="why" className="site-anchor border-t">
      <div className="site-container py-20 md:py-28">
        <SectionHeading title={L(content.why.title)} text={L(content.why.text)} />
        <dl className={cn('grid gap-px overflow-hidden rounded-xl border bg-border sm:grid-cols-2', content.figures.length >= 4 ? 'lg:grid-cols-4' : 'lg:grid-cols-3')}>
          {content.figures.map((f, i) => (
            <div key={i} className="site-reveal bg-background flex flex-col-reverse gap-2 p-8">
              <dt className="text-muted-foreground text-sm leading-snug">{L(f.label)}</dt>
              <dd className="text-primary text-4xl font-semibold tracking-tight tabular-nums md:text-5xl" dir="ltr">{f.value}</dd>
            </div>
          ))}
        </dl>
      </div>
    </section>
  );
}

function Brands({ content, L }: { content: ShowcaseContent; L: L }) {
  return (
    <section id="brands" className="site-anchor border-t">
      <div className="site-container py-16 md:py-20">
        <h2 className="text-muted-foreground mb-8 text-center text-sm font-medium">{L(content.brands.title)}</h2>
        <ul className="flex flex-wrap items-center justify-center gap-x-12 gap-y-8">
          {content.brandItems.map((b, i) => {
            const mark = b.logoId
              // eslint-disable-next-line @next/next/no-img-element -- public tenant file served by the API with long-lived cache headers
              ? <img src={publicFileUrl(b.logoId)} alt={b.name} loading="lazy" className="h-9 w-auto max-w-[140px] object-contain opacity-70 grayscale transition hover:opacity-100 hover:grayscale-0" />
              : <span className="text-muted-foreground text-lg font-semibold tracking-tight">{b.name}</span>;
            return (
              <li key={i} className="site-reveal">
                {b.url ? <a href={b.url} target="_blank" rel="noopener" className="focus-visible:outline-ring rounded focus-visible:outline-2 focus-visible:outline-offset-4">{mark}</a> : mark}
              </li>
            );
          })}
        </ul>
      </div>
    </section>
  );
}

function About({ content, L }: { content: ShowcaseContent; L: L }) {
  const paragraphs = L(content.about.text).split(/\n{2,}/).filter(Boolean);
  return (
    <section id="about" className="site-anchor bg-muted/50 border-t">
      <div className="site-container grid items-center gap-12 py-20 md:py-28 lg:grid-cols-2 lg:gap-20">
        <ImageSlot id={content.about.imageId} alt={L(content.about.title)} className="aspect-[4/3] w-full rounded-2xl" />
        <div className="site-reveal">
          <h2 className="text-3xl font-semibold tracking-tight text-balance md:text-4xl">{L(content.about.title)}</h2>
          <div className="text-muted-foreground mt-6 space-y-4 text-lg leading-relaxed text-pretty">
            {paragraphs.map((p, i) => <p key={i} className="whitespace-pre-line">{p}</p>)}
          </div>
        </div>
      </div>
    </section>
  );
}

function Contact({ content, L, preview }: { content: ShowcaseContent; L: L; preview: boolean }) {
  const t = useTranslations('site');
  const c = content.contact;
  const address = L(c.address);
  const whatsapp = c.whatsapp?.replace(/[^\d]/g, '');
  const mapQuery = address ? `https://maps.google.com/maps?q=${encodeURIComponent(address)}&output=embed` : null;
  const item = (Icon: LucideIcon, label: string, value: React.ReactNode) => (
    <div className="flex gap-4">
      <Icon className="text-primary mt-0.5 size-5 shrink-0" strokeWidth={1.75} aria-hidden />
      <div>
        <dt className="text-muted-foreground text-sm">{label}</dt>
        <dd className="mt-0.5 font-medium">{value}</dd>
      </div>
    </div>
  );

  return (
    <section id="contact" className="site-anchor border-t">
      <div className="site-container py-20 md:py-28">
        <SectionHeading title={L(c.title)} text={L(c.text)} />
        <div className="grid gap-12 lg:grid-cols-[1.3fr_1fr] lg:gap-16">
          <div className="site-reveal"><ContactForm preview={preview} /></div>
          <div className="flex flex-col gap-8">
            <dl className="grid gap-6">
              {address && item(MapPin, t('address'), <span className="whitespace-pre-line">{address}</span>)}
              {c.phone && item(Phone, t('phone'), <a href={`tel:${c.phone.replace(/\s/g, '')}`} dir="ltr" className="hover:text-primary">{c.phone}</a>)}
              {c.email && item(Mail, t('email'), <a href={`mailto:${c.email}`} dir="ltr" className="hover:text-primary break-all">{c.email}</a>)}
              {L(c.hours) && item(Clock, t('hours'), <span className="font-normal">{L(c.hours)}</span>)}
            </dl>
            {whatsapp && (
              <a href={`https://wa.me/${whatsapp}`} target="_blank" rel="noopener"
                className="hover:bg-muted focus-visible:outline-ring inline-flex h-11 w-fit items-center gap-2 rounded-md border px-5 text-sm font-medium transition-colors focus-visible:outline-2 focus-visible:outline-offset-2">
                <MessageCircle className="size-4" aria-hidden />{t('whatsapp')}
              </a>
            )}
            {mapQuery && (
              <div className="overflow-hidden rounded-xl border">
                <iframe title={t('map')} src={mapQuery} loading="lazy" referrerPolicy="no-referrer-when-downgrade" className="aspect-[4/3] w-full border-0 grayscale-[30%]" />
                {c.mapsUrl && (
                  <a href={c.mapsUrl} target="_blank" rel="noopener" className="hover:bg-muted flex items-center justify-between border-t px-4 py-3 text-sm font-medium">
                    {t('openMap')}<ArrowUpRight className="size-4 rtl:-scale-x-100" aria-hidden />
                  </a>
                )}
              </div>
            )}
          </div>
        </div>
      </div>
    </section>
  );
}

/**
 * Dark footer: identity, address, phone, e-mail and social networks. The legal identifiers (ICE, RC, IF) only come
 * when the administrator chose to publish them; otherwise the API sends them empty.
 */
function Footer({ branding, company, content }: { branding: PublicBranding; company: PublicCompany; content: ShowcaseContent }) {
  const t = useTranslations('site');
  const locale = useLocale();
  const social = content.contact.social;
  const socials = (['facebook', 'instagram', 'linkedin', 'youtube', 'tiktok', 'x'] as const).filter((k) => social[k]);
  const legal = [
    company.ice && `${t('legal.ice')} ${company.ice}`,
    company.rc && `${t('legal.rc')} ${company.rc}`,
    company.identifiantFiscal && `${t('legal.if')} ${company.identifiantFiscal}`,
  ].filter(Boolean) as string[];
  const address = pick(content.contact.address, locale) || [company.address, company.city].filter(Boolean).join(', ');
  const phone = content.contact.phone || company.phone;
  const email = content.contact.email || company.email;
  const name = company.legalName || branding.name;

  return (
    // The « dark » scope switches the colour tokens, so the footer stays dark in both themes.
    <footer className="dark bg-background text-foreground border-t">
      <div className="site-container grid gap-10 py-14 md:grid-cols-[1.5fr_1fr]">
        <div className="flex flex-col gap-4">
          <BrandMark branding={branding} tone="dark" />
          <div className="text-muted-foreground space-y-1.5 text-sm">
            <p className="text-foreground font-medium">{name}</p>
            {address && <p className="whitespace-pre-line">{address}</p>}
            {phone && <p><a href={`tel:${phone.replace(/\s/g, '')}`} dir="ltr" className="hover:text-foreground">{phone}</a></p>}
            {email && <p><a href={`mailto:${email}`} dir="ltr" className="hover:text-foreground break-all">{email}</a></p>}
          </div>
        </div>
        {socials.length > 0 && (
          <ul className="grid content-start gap-2.5 text-sm" aria-label={t('social')}>
            {socials.map((k) => (
              <li key={k}><a href={social[k]!} target="_blank" rel="noopener" className="text-muted-foreground hover:text-foreground">{t(`networks.${k}`)}</a></li>
            ))}
          </ul>
        )}
      </div>
      <div className="border-t">
        <div className="site-container text-muted-foreground flex flex-col gap-2 py-6 text-xs sm:flex-row sm:items-center sm:justify-between">
          <p>© {new Date().getFullYear()} {name}. {t('rights')}</p>
          {legal.length > 0 && <p dir="ltr" className="text-start">{legal.join(' · ')}</p>}
        </div>
      </div>
    </footer>
  );
}
