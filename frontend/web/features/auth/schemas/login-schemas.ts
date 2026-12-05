import { z } from "zod";

/**
 * Indian mobile number as people type it ("98765 43210", "+91 98765-43210", "09876543210").
 * Normalised to 10 digits; the API validates again (client validation is for user experience only).
 * Messages are translation keys.
 */
export const phoneSchema = z
  .string()
  .transform((value) => value.replace(/[\s\-().+]/g, ""))
  .transform((digits) =>
    digits.length === 12 && digits.startsWith("91")
      ? digits.slice(2)
      : digits.length === 11 && digits.startsWith("0")
        ? digits.slice(1)
        : digits,
  )
  .pipe(z.string().regex(/^[6-9]\d{9}$/, "validation.phone"));

export const phoneStepSchema = z.object({ phone: phoneSchema });

export const otpStepSchema = z.object({
  code: z
    .string()
    .trim()
    .regex(/^\d{6}$/, "validation.otp"),
});

export type PhoneStepInput = z.input<typeof phoneStepSchema>;
export type OtpStepInput = z.input<typeof otpStepSchema>;
