import { z } from 'zod';

/**
 * Client-side mirrors of the API rules (Application/Common/Validation.cs), so most mistakes are
 * caught before a round trip. Messages are keys of the `validation` namespace (see FormMessage).
 */
const optionalText = (pattern: RegExp, message: string) =>
  z.string().trim().refine((v) => v === '' || pattern.test(v), message).nullable().optional();

/** Moroccan ICE: exactly 15 digits, empty allowed. */
export const iceSchema = optionalText(/^\d{15}$/, 'ice');
/** Digits with the usual separators and an optional leading +, empty allowed. */
export const phoneSchema = optionalText(/^\+?[0-9][0-9 ().-]{5,24}$/, 'phone');
/** Moroccan RIB: 24 digits, spaces tolerated, empty allowed. */
export const ribSchema = z.string().trim().refine((v) => v === '' || /^\d{24}$/.test(v.replaceAll(' ', '')), 'rib').nullable().optional();
export const optionalEmailSchema = z.string().trim().max(254, 'invalid').refine((v) => v === '' || z.email().safeParse(v).success, 'email').nullable().optional();
/** 8 characters, an upper-case letter and a digit (API PASSWORD_POLICY). */
export const passwordSchema = z.string().refine((v) => v.length >= 8 && /[A-Z]/.test(v) && /\d/.test(v), 'passwordPolicy');
export const nonNegative = z.number({ error: 'number' }).min(0, 'nonNegative');
export const percent = z.number({ error: 'number' }).min(0, 'percent').max(100, 'percent');
