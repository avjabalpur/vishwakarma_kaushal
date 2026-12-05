-- 0013: regions reference data (Indian states / union territories and major cities).
-- Every region starts INACTIVE: launch cities are not decided yet (CLAUDE.md). Activating a region is a data change.
-- English names are reviewed; Hindi names are drafts (is_reviewed = false) until checked by a reviewer.

-- States and union territories (top level)
INSERT INTO regions (kind, slug) VALUES
  ('state', 'andhra-pradesh'), ('state', 'arunachal-pradesh'), ('state', 'assam'), ('state', 'bihar'),
  ('state', 'chhattisgarh'), ('state', 'goa'), ('state', 'gujarat'), ('state', 'haryana'),
  ('state', 'himachal-pradesh'), ('state', 'jharkhand'), ('state', 'karnataka'), ('state', 'kerala'),
  ('state', 'madhya-pradesh'), ('state', 'maharashtra'), ('state', 'manipur'), ('state', 'meghalaya'),
  ('state', 'mizoram'), ('state', 'nagaland'), ('state', 'odisha'), ('state', 'punjab'),
  ('state', 'rajasthan'), ('state', 'sikkim'), ('state', 'tamil-nadu'), ('state', 'telangana'),
  ('state', 'tripura'), ('state', 'uttar-pradesh'), ('state', 'uttarakhand'), ('state', 'west-bengal'),
  ('state', 'andaman-and-nicobar-islands'), ('state', 'chandigarh'),
  ('state', 'dadra-and-nagar-haveli-and-daman-and-diu'), ('state', 'delhi'),
  ('state', 'jammu-and-kashmir'), ('state', 'ladakh'), ('state', 'lakshadweep'), ('state', 'puducherry');

-- Major cities, with their centre point (longitude, latitude)
INSERT INTO regions (parent_id, kind, slug, center)
SELECT s.id, 'city', c.slug, ST_SetSRID(ST_MakePoint(c.lng, c.lat), 4326)::geography
FROM (VALUES
  ('delhi',          'new-delhi',  77.2090, 28.6139),
  ('rajasthan',      'jaipur',     75.7873, 26.9124),
  ('rajasthan',      'jodhpur',    73.0243, 26.2389),
  ('rajasthan',      'udaipur',    73.7125, 24.5854),
  ('uttar-pradesh',  'lucknow',    80.9462, 26.8467),
  ('uttar-pradesh',  'kanpur',     80.3319, 26.4499),
  ('uttar-pradesh',  'varanasi',   82.9739, 25.3176),
  ('uttar-pradesh',  'agra',       78.0081, 27.1767),
  ('madhya-pradesh', 'bhopal',     77.4126, 23.2599),
  ('madhya-pradesh', 'indore',     75.8577, 22.7196),
  ('gujarat',        'ahmedabad',  72.5714, 23.0225),
  ('gujarat',        'surat',      72.8311, 21.1702),
  ('maharashtra',    'mumbai',     72.8777, 19.0760),
  ('maharashtra',    'pune',       73.8567, 18.5204),
  ('maharashtra',    'nagpur',     79.0882, 21.1458),
  ('bihar',          'patna',      85.1376, 25.5941),
  ('haryana',        'gurugram',   77.0266, 28.4595),
  ('haryana',        'faridabad',  77.3178, 28.4089),
  ('punjab',         'ludhiana',   75.8573, 30.9010),
  ('karnataka',      'bengaluru',  77.5946, 12.9716),
  ('telangana',      'hyderabad',  78.4867, 17.3850),
  ('tamil-nadu',     'chennai',    80.2707, 13.0827),
  ('west-bengal',    'kolkata',    88.3639, 22.5726),
  ('chhattisgarh',   'raipur',     81.6296, 21.2514),
  ('jharkhand',      'ranchi',     85.3096, 23.3441),
  ('uttarakhand',    'dehradun',   78.0322, 30.3165)
) AS c(state_slug, slug, lng, lat)
JOIN regions s ON s.slug = c.state_slug AND s.parent_id IS NULL;

-- Names
INSERT INTO region_translations (region_id, locale, name, is_reviewed)
SELECT r.id, v.locale, v.name, v.locale = 'en'
FROM regions r
JOIN (VALUES
  ('andhra-pradesh', 'Andhra Pradesh', 'आंध्र प्रदेश'),
  ('arunachal-pradesh', 'Arunachal Pradesh', 'अरुणाचल प्रदेश'),
  ('assam', 'Assam', 'असम'),
  ('bihar', 'Bihar', 'बिहार'),
  ('chhattisgarh', 'Chhattisgarh', 'छत्तीसगढ़'),
  ('goa', 'Goa', 'गोवा'),
  ('gujarat', 'Gujarat', 'गुजरात'),
  ('haryana', 'Haryana', 'हरियाणा'),
  ('himachal-pradesh', 'Himachal Pradesh', 'हिमाचल प्रदेश'),
  ('jharkhand', 'Jharkhand', 'झारखंड'),
  ('karnataka', 'Karnataka', 'कर्नाटक'),
  ('kerala', 'Kerala', 'केरल'),
  ('madhya-pradesh', 'Madhya Pradesh', 'मध्य प्रदेश'),
  ('maharashtra', 'Maharashtra', 'महाराष्ट्र'),
  ('manipur', 'Manipur', 'मणिपुर'),
  ('meghalaya', 'Meghalaya', 'मेघालय'),
  ('mizoram', 'Mizoram', 'मिज़ोरम'),
  ('nagaland', 'Nagaland', 'नागालैंड'),
  ('odisha', 'Odisha', 'ओडिशा'),
  ('punjab', 'Punjab', 'पंजाब'),
  ('rajasthan', 'Rajasthan', 'राजस्थान'),
  ('sikkim', 'Sikkim', 'सिक्किम'),
  ('tamil-nadu', 'Tamil Nadu', 'तमिलनाडु'),
  ('telangana', 'Telangana', 'तेलंगाना'),
  ('tripura', 'Tripura', 'त्रिपुरा'),
  ('uttar-pradesh', 'Uttar Pradesh', 'उत्तर प्रदेश'),
  ('uttarakhand', 'Uttarakhand', 'उत्तराखंड'),
  ('west-bengal', 'West Bengal', 'पश्चिम बंगाल'),
  ('andaman-and-nicobar-islands', 'Andaman and Nicobar Islands', 'अंडमान और निकोबार द्वीपसमूह'),
  ('chandigarh', 'Chandigarh', 'चंडीगढ़'),
  ('dadra-and-nagar-haveli-and-daman-and-diu', 'Dadra and Nagar Haveli and Daman and Diu', 'दादरा और नगर हवेली और दमन और दीव'),
  ('delhi', 'Delhi', 'दिल्ली'),
  ('jammu-and-kashmir', 'Jammu and Kashmir', 'जम्मू और कश्मीर'),
  ('ladakh', 'Ladakh', 'लद्दाख'),
  ('lakshadweep', 'Lakshadweep', 'लक्षद्वीप'),
  ('puducherry', 'Puducherry', 'पुडुचेरी'),
  ('new-delhi', 'New Delhi', 'नई दिल्ली'),
  ('jaipur', 'Jaipur', 'जयपुर'),
  ('jodhpur', 'Jodhpur', 'जोधपुर'),
  ('udaipur', 'Udaipur', 'उदयपुर'),
  ('lucknow', 'Lucknow', 'लखनऊ'),
  ('kanpur', 'Kanpur', 'कानपुर'),
  ('varanasi', 'Varanasi', 'वाराणसी'),
  ('agra', 'Agra', 'आगरा'),
  ('bhopal', 'Bhopal', 'भोपाल'),
  ('indore', 'Indore', 'इंदौर'),
  ('ahmedabad', 'Ahmedabad', 'अहमदाबाद'),
  ('surat', 'Surat', 'सूरत'),
  ('mumbai', 'Mumbai', 'मुंबई'),
  ('pune', 'Pune', 'पुणे'),
  ('nagpur', 'Nagpur', 'नागपुर'),
  ('patna', 'Patna', 'पटना'),
  ('gurugram', 'Gurugram', 'गुरुग्राम'),
  ('faridabad', 'Faridabad', 'फ़रीदाबाद'),
  ('ludhiana', 'Ludhiana', 'लुधियाना'),
  ('bengaluru', 'Bengaluru', 'बेंगलुरु'),
  ('hyderabad', 'Hyderabad', 'हैदराबाद'),
  ('chennai', 'Chennai', 'चेन्नई'),
  ('kolkata', 'Kolkata', 'कोलकाता'),
  ('raipur', 'Raipur', 'रायपुर'),
  ('ranchi', 'Ranchi', 'रांची'),
  ('dehradun', 'Dehradun', 'देहरादून')
) AS n(slug, name_en, name_hi) ON n.slug = r.slug
CROSS JOIN LATERAL (VALUES ('en', n.name_en), ('hi', n.name_hi)) AS v(locale, name);
