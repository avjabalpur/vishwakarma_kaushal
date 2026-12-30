-- 0046: the commission rates are shown and entered in percent on the settings page (stored as before: 500 = 5%), so their
-- texts no longer speak of basis points. The Hindi texts are drafts (is_reviewed stays false).
--   * payment_instructions is now also shown to applicants who still have to pay the joining fee.

UPDATE app_setting_translations t
SET label = v.label, description = v.description, is_reviewed = v.is_reviewed
FROM app_settings s,
     (VALUES
        ('commission.rate_individual_bps', 'en', 'Commission for individual professionals (%)',
         'Share of the work amount (without the visit charge) of each completed booking. For example 5 or 7.5.', true),
        ('commission.rate_individual_bps', 'hi', 'व्यक्तिगत पेशेवरों का कमीशन (%)',
         'हर पूरी हुई बुकिंग की काम की राशि (विज़िट शुल्क के बिना) का हिस्सा। उदाहरण: 5 या 7.5।', false),
        ('commission.rate_business_bps', 'en', 'Commission for business accounts (%)',
         'Share of the work amount (without the visit charge) of each completed booking. For example 4 or 4.5.', true),
        ('commission.rate_business_bps', 'hi', 'व्यवसाय खातों का कमीशन (%)',
         'हर पूरी हुई बुकिंग की काम की राशि (विज़िट शुल्क के बिना) का हिस्सा। उदाहरण: 4 या 4.5।', false),
        ('commission.payment_instructions', 'en', 'How professionals pay the platform',
         'Shown to professionals on their payments page and to applicants who still have to pay the joining fee, for example the platform''s UPI ID or bank account.', true),
        ('commission.payment_instructions', 'hi', 'पेशेवर प्लेटफ़ॉर्म को कैसे भुगतान करें',
         'पेशेवरों को उनके भुगतान पेज पर और उन आवेदकों को दिखाया जाता है जिन्हें जॉइनिंग फ़ीस देनी बाकी है, जैसे प्लेटफ़ॉर्म की UPI आईडी या बैंक खाता।', false)
     ) AS v (key, locale, label, description, is_reviewed)
WHERE s.key = v.key AND t.setting_id = s.id AND t.locale = v.locale;
