import { hasLocale } from 'next-intl';
import { getRequestConfig } from 'next-intl/server';
import { routing } from './routing';

export default getRequestConfig(async ({ requestLocale }) => {
  const requested = await requestLocale;
  const locale = hasLocale(routing.locales, requested) ? requested : routing.defaultLocale;

  return {
    locale,
    messages: (await import(`../../messages/${locale}.json`)).default,
    timeZone: 'Africa/Casablanca',
    // Western digits (0-9) in every locale, Arabic included.
    formats: {
      number: {
        money: { style: 'currency', currency: 'MAD', numberingSystem: 'latn' },
        qty: { maximumFractionDigits: 3, numberingSystem: 'latn' },
      },
      dateTime: {
        short: { day: '2-digit', month: '2-digit', year: 'numeric', numberingSystem: 'latn' },
        long: { day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit', numberingSystem: 'latn' },
      },
    },
  };
});
