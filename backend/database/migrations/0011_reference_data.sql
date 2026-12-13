-- 0011: reference data. GENERATED from docs/product/service-categories.md; edit that file and regenerate.
-- 16 trades, 86 services. English names are reviewed; Hindi names are drafts (is_reviewed = false).

-- Trades (top-level categories)
INSERT INTO categories (slug, sort_order) VALUES
  ('welding-fabrication', 10),
  ('carpentry', 20),
  ('electrical', 30),
  ('plumbing', 40),
  ('tiles-flooring', 50),
  ('masonry', 60),
  ('house-construction', 70),
  ('painting', 80),
  ('waterproofing', 90),
  ('pop-false-ceiling', 100),
  ('aluminium-glass', 110),
  ('blacksmith', 120),
  ('stone-sculpture', 130),
  ('metal-utensils', 140),
  ('jewellery', 150),
  ('appliance-repair', 160);

-- Services (child categories)
INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('gate-grill-fabrication', 10),
  ('window-grill', 20),
  ('railing-fabrication', 30),
  ('shed-roofing-structure', 40),
  ('rolling-shutter', 50),
  ('ss-fabrication', 60),
  ('welding-repair', 70)
) AS v(slug, sort_order) WHERE p.slug = 'welding-fabrication';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('furniture-making', 10),
  ('furniture-repair', 20),
  ('doors-windows-wood', 30),
  ('modular-kitchen', 40),
  ('wardrobe-cupboard', 50),
  ('bed-sofa-making', 60),
  ('wooden-flooring-panelling', 70),
  ('door-lock-fitting', 80)
) AS v(slug, sort_order) WHERE p.slug = 'carpentry';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('house-wiring', 10),
  ('switch-socket-board', 20),
  ('fan-light-installation', 30),
  ('mcb-distribution-board', 40),
  ('inverter-battery', 50),
  ('earthing', 60),
  ('electrical-fault-repair', 70),
  ('cctv-doorbell', 80)
) AS v(slug, sort_order) WHERE p.slug = 'electrical';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('tap-leak-repair', 10),
  ('pipeline-fitting', 20),
  ('bathroom-fittings', 30),
  ('water-tank', 40),
  ('motor-pump', 50),
  ('drain-blockage', 60),
  ('geyser-installation', 70)
) AS v(slug, sort_order) WHERE p.slug = 'plumbing';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('floor-tiling', 10),
  ('wall-tiling', 20),
  ('bathroom-kitchen-tiling', 30),
  ('marble-granite-fitting', 40),
  ('floor-polishing', 50),
  ('tile-repair-grouting', 60)
) AS v(slug, sort_order) WHERE p.slug = 'tiles-flooring';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('brickwork', 10),
  ('plastering', 20),
  ('concrete-rcc', 30),
  ('boundary-wall', 40),
  ('masonry-repair', 50)
) AS v(slug, sort_order) WHERE p.slug = 'masonry';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('complete-house-construction', 10),
  ('foundation-work', 20),
  ('roof-slab', 30),
  ('house-extension', 40),
  ('house-renovation', 50),
  ('construction-contractor', 60),
  ('demolition', 70)
) AS v(slug, sort_order) WHERE p.slug = 'house-construction';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('interior-painting', 10),
  ('exterior-painting', 20),
  ('wall-putty', 30),
  ('texture-painting', 40),
  ('wood-polish', 50),
  ('metal-painting', 60)
) AS v(slug, sort_order) WHERE p.slug = 'painting';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('roof-waterproofing', 10),
  ('bathroom-waterproofing', 20),
  ('wall-seepage', 30),
  ('water-tank-waterproofing', 40)
) AS v(slug, sort_order) WHERE p.slug = 'waterproofing';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('pop-ceiling', 10),
  ('gypsum-ceiling', 20),
  ('pop-cornice-design', 30),
  ('pvc-ceiling', 40)
) AS v(slug, sort_order) WHERE p.slug = 'pop-false-ceiling';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('aluminium-windows', 10),
  ('upvc-windows', 20),
  ('aluminium-partition', 30),
  ('glass-fitting', 40),
  ('mosquito-net', 50)
) AS v(slug, sort_order) WHERE p.slug = 'aluminium-glass';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('agricultural-tools', 10),
  ('tool-sharpening', 20),
  ('iron-implements', 30),
  ('cart-trolley-repair', 40)
) AS v(slug, sort_order) WHERE p.slug = 'blacksmith';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('idol-making', 10),
  ('stone-carving', 20),
  ('temple-construction', 30),
  ('marble-inlay', 40)
) AS v(slug, sort_order) WHERE p.slug = 'stone-sculpture';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('utensil-repair', 10),
  ('kalai-tinning', 20),
  ('brass-copper-work', 30)
) AS v(slug, sort_order) WHERE p.slug = 'metal-utensils';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('jewellery-making', 10),
  ('jewellery-repair', 20),
  ('jewellery-polishing', 30)
) AS v(slug, sort_order) WHERE p.slug = 'jewellery';

INSERT INTO categories (parent_id, slug, sort_order)
SELECT p.id, v.slug, v.sort_order FROM categories p, (VALUES
  ('ac-service', 10),
  ('refrigerator-repair', 20),
  ('washing-machine-repair', 30),
  ('ro-water-purifier', 40),
  ('cooler-repair', 50)
) AS v(slug, sort_order) WHERE p.slug = 'appliance-repair';

-- Translations
INSERT INTO category_translations (category_id, locale, name, is_reviewed)
SELECT c.id, v.locale, v.name, v.is_reviewed FROM categories c JOIN (VALUES
  ('welding-fabrication', 'en', 'Welding & Fabrication', true),
  ('welding-fabrication', 'hi', 'वेल्डिंग और फैब्रिकेशन', false),
  ('carpentry', 'en', 'Carpentry', true),
  ('carpentry', 'hi', 'बढ़ई का काम', false),
  ('electrical', 'en', 'Electrical Work', true),
  ('electrical', 'hi', 'बिजली का काम', false),
  ('plumbing', 'en', 'Plumbing', true),
  ('plumbing', 'hi', 'प्लंबिंग', false),
  ('tiles-flooring', 'en', 'Tiles & Flooring', true),
  ('tiles-flooring', 'hi', 'टाइल्स और फ़र्श', false),
  ('masonry', 'en', 'Masonry (Mistri Work)', true),
  ('masonry', 'hi', 'राजमिस्त्री का काम', false),
  ('house-construction', 'en', 'House Construction & Renovation', true),
  ('house-construction', 'hi', 'मकान निर्माण और मरम्मत', false),
  ('painting', 'en', 'Painting & Polishing', true),
  ('painting', 'hi', 'पेंटिंग और पॉलिश', false),
  ('waterproofing', 'en', 'Waterproofing', true),
  ('waterproofing', 'hi', 'वॉटरप्रूफ़िंग', false),
  ('pop-false-ceiling', 'en', 'POP & False Ceiling', true),
  ('pop-false-ceiling', 'hi', 'पीओपी और फ़ॉल्स सीलिंग', false),
  ('aluminium-glass', 'en', 'Aluminium, Glass & UPVC', true),
  ('aluminium-glass', 'hi', 'एल्युमिनियम, कांच और यूपीवीसी', false),
  ('blacksmith', 'en', 'Blacksmith (Lohar) Work', true),
  ('blacksmith', 'hi', 'लोहार का काम', false),
  ('stone-sculpture', 'en', 'Stone Work & Sculpture (Shilpi)', true),
  ('stone-sculpture', 'hi', 'पत्थर और मूर्ति शिल्प', false),
  ('metal-utensils', 'en', 'Metal & Utensil Work (Kansara / Thathera)', true),
  ('metal-utensils', 'hi', 'बर्तन और धातु का काम', false),
  ('jewellery', 'en', 'Jewellery (Sunar) Work', true),
  ('jewellery', 'hi', 'सुनार का काम', false),
  ('appliance-repair', 'en', 'Appliance Repair & Installation', true),
  ('appliance-repair', 'hi', 'उपकरण मरम्मत और फ़िटिंग', false),
  ('gate-grill-fabrication', 'en', 'Gate & grill fabrication', true),
  ('gate-grill-fabrication', 'hi', 'गेट और ग्रिल बनाना', false),
  ('window-grill', 'en', 'Window grills', true),
  ('window-grill', 'hi', 'खिड़की की ग्रिल', false),
  ('railing-fabrication', 'en', 'Staircase & balcony railings', true),
  ('railing-fabrication', 'hi', 'सीढ़ी और बालकनी रेलिंग', false),
  ('shed-roofing-structure', 'en', 'Tin shed & roofing structures', true),
  ('shed-roofing-structure', 'hi', 'टीन शेड और छत ढांचा', false),
  ('rolling-shutter', 'en', 'Rolling shutters (new & repair)', true),
  ('rolling-shutter', 'hi', 'रोलिंग शटर (नया और मरम्मत)', false),
  ('ss-fabrication', 'en', 'Stainless steel fabrication', true),
  ('ss-fabrication', 'hi', 'स्टेनलेस स्टील फैब्रिकेशन', false),
  ('welding-repair', 'en', 'Welding repair work', true),
  ('welding-repair', 'hi', 'वेल्डिंग मरम्मत', false),
  ('furniture-making', 'en', 'Furniture making', true),
  ('furniture-making', 'hi', 'फ़र्नीचर बनाना', false),
  ('furniture-repair', 'en', 'Furniture repair', true),
  ('furniture-repair', 'hi', 'फ़र्नीचर मरम्मत', false),
  ('doors-windows-wood', 'en', 'Wooden doors & windows', true),
  ('doors-windows-wood', 'hi', 'लकड़ी के दरवाज़े और खिड़कियाँ', false),
  ('Door repair', 'en', 'Door repair', true),
  ('Door repair', 'hi', 'दरवाज़ा मरम्मत', false),
  ('modular-kitchen', 'en', 'Modular kitchen', true),
  ('modular-kitchen', 'hi', 'मॉड्यूलर किचन', false),
  ('wardrobe-cupboard', 'en', 'Wardrobes & cupboards', true),
  ('wardrobe-cupboard', 'hi', 'अलमारी और कबर्ड', false),
  ('bed-sofa-making', 'en', 'Beds & sofas', true),
  ('bed-sofa-making', 'hi', 'पलंग और सोफ़ा', false),
  ('wooden-flooring-panelling', 'en', 'Wooden flooring & wall panelling', true),
  ('wooden-flooring-panelling', 'hi', 'लकड़ी का फ़र्श और पैनलिंग', false),
  ('door-lock-fitting', 'en', 'Locks, hinges & handles fitting', true),
  ('door-lock-fitting', 'hi', 'ताला, कब्ज़ा और हैंडल फ़िटिंग', false),
  ('house-wiring', 'en', 'House wiring (new & rewiring)', true),
  ('house-wiring', 'hi', 'घर की वायरिंग', false),
  ('switch-socket-board', 'en', 'Switches, sockets & boards', true),
  ('switch-socket-board', 'hi', 'स्विच, सॉकेट और बोर्ड', false),
  ('fan-light-installation', 'en', 'Fan & light installation', true),
  ('fan-light-installation', 'hi', 'पंखा और लाइट लगाना', false),
  ('mcb-distribution-board', 'en', 'MCB & distribution board', true),
  ('mcb-distribution-board', 'hi', 'एमसीबी और डिस्ट्रीब्यूशन बोर्ड', false),
  ('inverter-battery', 'en', 'Inverter & battery installation', true),
  ('inverter-battery', 'hi', 'इन्वर्टर और बैटरी लगाना', false),
  ('earthing', 'en', 'Earthing', true),
  ('earthing', 'hi', 'अर्थिंग', false),
  ('electrical-fault-repair', 'en', 'Electrical fault repair', true),
  ('electrical-fault-repair', 'hi', 'बिजली की खराबी ठीक करना', false),
  ('cctv-doorbell', 'en', 'CCTV & video doorbell installation', true),
  ('cctv-doorbell', 'hi', 'सीसीटीवी और डोरबेल लगाना', false),
  ('tap-leak-repair', 'en', 'Tap & leakage repair', true),
  ('tap-leak-repair', 'hi', 'नल और लीकेज मरम्मत', false),
  ('pipeline-fitting', 'en', 'Pipeline fitting', true),
  ('pipeline-fitting', 'hi', 'पाइपलाइन फ़िटिंग', false),
  ('bathroom-fittings', 'en', 'Bathroom & sanitary fittings', true),
  ('bathroom-fittings', 'hi', 'बाथरूम और सैनिटरी फ़िटिंग', false),
  ('water-tank', 'en', 'Water tank installation & cleaning', true),
  ('water-tank', 'hi', 'पानी की टंकी लगाना और सफ़ाई', false),
  ('motor-pump', 'en', 'Water motor & pump', true),
  ('motor-pump', 'hi', 'पानी की मोटर और पंप', false),
  ('drain-blockage', 'en', 'Drain & blockage cleaning', true),
  ('drain-blockage', 'hi', 'नाली और ब्लॉकेज सफ़ाई', false),
  ('geyser-installation', 'en', 'Geyser installation', true),
  ('geyser-installation', 'hi', 'गीज़र लगाना', false),
  ('floor-tiling', 'en', 'Floor tiling', true),
  ('floor-tiling', 'hi', 'फ़र्श पर टाइल्स', false),
  ('wall-tiling', 'en', 'Wall tiling', true),
  ('wall-tiling', 'hi', 'दीवार पर टाइल्स', false),
  ('bathroom-kitchen-tiling', 'en', 'Bathroom & kitchen tiling', true),
  ('bathroom-kitchen-tiling', 'hi', 'बाथरूम और किचन टाइल्स', false),
  ('marble-granite-fitting', 'en', 'Marble & granite fitting', true),
  ('marble-granite-fitting', 'hi', 'मार्बल और ग्रेनाइट फ़िटिंग', false),
  ('floor-polishing', 'en', 'Floor & marble polishing', true),
  ('floor-polishing', 'hi', 'फ़र्श और मार्बल पॉलिश', false),
  ('tile-repair-grouting', 'en', 'Tile repair & grouting', true),
  ('tile-repair-grouting', 'hi', 'टाइल मरम्मत और ग्राउटिंग', false),
  ('brickwork', 'en', 'Brickwork', true),
  ('brickwork', 'hi', 'ईंट की चिनाई', false),
  ('plastering', 'en', 'Plastering', true),
  ('plastering', 'hi', 'प्लास्टर', false),
  ('concrete-rcc', 'en', 'Concrete & RCC work', true),
  ('concrete-rcc', 'hi', 'कंक्रीट और आरसीसी का काम', false),
  ('boundary-wall', 'en', 'Boundary walls', true),
  ('boundary-wall', 'hi', 'चारदीवारी', false),
  ('masonry-repair', 'en', 'Cracks & masonry repair', true),
  ('masonry-repair', 'hi', 'दरार और चिनाई मरम्मत', false),
  ('complete-house-construction', 'en', 'Complete house construction', true),
  ('complete-house-construction', 'hi', 'पूरा मकान बनवाना', false),
  ('foundation-work', 'en', 'Foundation work', true),
  ('foundation-work', 'hi', 'नींव का काम', false),
  ('roof-slab', 'en', 'Roof slab (lintel & lenter)', true),
  ('roof-slab', 'hi', 'छत की ढलाई (लिंटर)', false),
  ('house-extension', 'en', 'Extra floor / room extension', true),
  ('house-extension', 'hi', 'अतिरिक्त मंज़िल / कमरा बनवाना', false),
  ('house-renovation', 'en', 'House renovation', true),
  ('house-renovation', 'hi', 'मकान की मरम्मत और नवीनीकरण', false),
  ('construction-contractor', 'en', 'Construction contractor (thekedar)', true),
  ('construction-contractor', 'hi', 'निर्माण ठेकेदार', false),
  ('demolition', 'en', 'Demolition', true),
  ('demolition', 'hi', 'तोड़-फोड़ का काम', false),
  ('interior-painting', 'en', 'Interior painting', true),
  ('interior-painting', 'hi', 'अंदर की पुताई', false),
  ('exterior-painting', 'en', 'Exterior painting', true),
  ('exterior-painting', 'hi', 'बाहर की पुताई', false),
  ('wall-putty', 'en', 'Wall putty', true),
  ('wall-putty', 'hi', 'वॉल पुट्टी', false),
  ('texture-painting', 'en', 'Texture & design painting', true),
  ('texture-painting', 'hi', 'टेक्सचर और डिज़ाइन पेंटिंग', false),
  ('wood-polish', 'en', 'Wood polish', true),
  ('wood-polish', 'hi', 'लकड़ी की पॉलिश', false),
  ('metal-painting', 'en', 'Grill & metal painting', true),
  ('metal-painting', 'hi', 'ग्रिल और लोहे की पेंटिंग', false),
  ('roof-waterproofing', 'en', 'Roof waterproofing', true),
  ('roof-waterproofing', 'hi', 'छत की वॉटरप्रूफ़िंग', false),
  ('bathroom-waterproofing', 'en', 'Bathroom waterproofing', true),
  ('bathroom-waterproofing', 'hi', 'बाथरूम की वॉटरप्रूफ़िंग', false),
  ('wall-seepage', 'en', 'Wall seepage & damp treatment', true),
  ('wall-seepage', 'hi', 'दीवार की सीलन का इलाज', false),
  ('water-tank-waterproofing', 'en', 'Water tank waterproofing', true),
  ('water-tank-waterproofing', 'hi', 'पानी की टंकी की वॉटरप्रूफ़िंग', false),
  ('pop-ceiling', 'en', 'POP ceiling', true),
  ('pop-ceiling', 'hi', 'पीओपी सीलिंग', false),
  ('gypsum-ceiling', 'en', 'Gypsum false ceiling', true),
  ('gypsum-ceiling', 'hi', 'जिप्सम फ़ॉल्स सीलिंग', false),
  ('pop-cornice-design', 'en', 'POP cornice & wall design', true),
  ('pop-cornice-design', 'hi', 'पीओपी कॉर्निस और दीवार डिज़ाइन', false),
  ('pvc-ceiling', 'en', 'PVC ceiling & wall panels', true),
  ('pvc-ceiling', 'hi', 'पीवीसी सीलिंग और पैनल', false),
  ('aluminium-windows', 'en', 'Aluminium windows & doors', true),
  ('aluminium-windows', 'hi', 'एल्युमिनियम खिड़की और दरवाज़े', false),
  ('upvc-windows', 'en', 'UPVC windows & doors', true),
  ('upvc-windows', 'hi', 'यूपीवीसी खिड़की और दरवाज़े', false),
  ('aluminium-partition', 'en', 'Aluminium partitions', true),
  ('aluminium-partition', 'hi', 'एल्युमिनियम पार्टीशन', false),
  ('glass-fitting', 'en', 'Glass & mirror fitting', true),
  ('glass-fitting', 'hi', 'कांच और शीशा फ़िटिंग', false),
  ('mosquito-net', 'en', 'Mosquito nets for windows', true),
  ('mosquito-net', 'hi', 'खिड़की की मच्छरदानी जाली', false),
  ('agricultural-tools', 'en', 'Agricultural tools making & repair', true),
  ('agricultural-tools', 'hi', 'खेती के औज़ार बनाना और मरम्मत', false),
  ('tool-sharpening', 'en', 'Tool sharpening', true),
  ('tool-sharpening', 'hi', 'औज़ार की धार लगाना', false),
  ('iron-implements', 'en', 'Iron boxes, trunks & implements', true),
  ('iron-implements', 'hi', 'लोहे के बक्से, संदूक और सामान', false),
  ('cart-trolley-repair', 'en', 'Cart & trolley repair', true),
  ('cart-trolley-repair', 'hi', 'गाड़ी और ट्रॉली मरम्मत', false),
  ('idol-making', 'en', 'Idol making', true),
  ('idol-making', 'hi', 'मूर्ति बनाना', false),
  ('stone-carving', 'en', 'Stone carving', true),
  ('stone-carving', 'hi', 'पत्थर की नक्काशी', false),
  ('temple-construction', 'en', 'Temple construction & carving', true),
  ('temple-construction', 'hi', 'मंदिर निर्माण और नक्काशी', false),
  ('marble-inlay', 'en', 'Marble inlay & stone decoration', true),
  ('marble-inlay', 'hi', 'मार्बल जड़ाई और पत्थर की सजावट', false),
  ('utensil-repair', 'en', 'Utensil repair', true),
  ('utensil-repair', 'hi', 'बर्तन मरम्मत', false),
  ('kalai-tinning', 'en', 'Kalai (tinning)', true),
  ('kalai-tinning', 'hi', 'बर्तनों पर कलई', false),
  ('brass-copper-work', 'en', 'Brass & copper work', true),
  ('brass-copper-work', 'hi', 'पीतल और तांबे का काम', false),
  ('jewellery-making', 'en', 'Jewellery making', true),
  ('jewellery-making', 'hi', 'आभूषण बनाना', false),
  ('jewellery-repair', 'en', 'Jewellery repair', true),
  ('jewellery-repair', 'hi', 'आभूषण मरम्मत', false),
  ('jewellery-polishing', 'en', 'Jewellery cleaning & polishing', true),
  ('jewellery-polishing', 'hi', 'आभूषण सफ़ाई और पॉलिश', false),
  ('ac-service', 'en', 'AC installation & service', true),
  ('ac-service', 'hi', 'एसी लगाना और सर्विस', false),
  ('refrigerator-repair', 'en', 'Refrigerator repair', true),
  ('refrigerator-repair', 'hi', 'फ़्रिज मरम्मत', false),
  ('washing-machine-repair', 'en', 'Washing machine repair', true),
  ('washing-machine-repair', 'hi', 'वॉशिंग मशीन मरम्मत', false),
  ('ro-water-purifier', 'en', 'RO water purifier service', true),
  ('ro-water-purifier', 'hi', 'आरओ वॉटर प्यूरीफ़ायर सर्विस', false),
  ('cooler-repair', 'en', 'Cooler repair', true),
  ('cooler-repair', 'hi', 'कूलर मरम्मत', false)
) AS v(slug, locale, name, is_reviewed) ON v.slug = c.slug;

-- Verification evidence types (decision D9: full Aadhaar required, everything else optional)
INSERT INTO evidence_types (code, category, is_required, sort_order) VALUES
  ('aadhaar_card', 'identity', true, 10),
  ('voter_id', 'identity', false, 20),
  ('pan_card', 'identity', false, 30),
  ('driving_licence', 'identity', false, 40),
  ('pm_vishwakarma_certificate', 'community', false, 50),
  ('samaj_letter', 'community', false, 60),
  ('caste_certificate', 'community', false, 70),
  ('skill_certificate', 'skill', false, 80),
  ('work_reference', 'skill', false, 90);

INSERT INTO evidence_type_translations (evidence_type_id, locale, name, is_reviewed)
SELECT e.id, v.locale, v.name, v.is_reviewed FROM evidence_types e JOIN (VALUES
  ('aadhaar_card', 'en', 'Aadhaar card (front and back)', true),
  ('aadhaar_card', 'hi', 'आधार कार्ड (आगे और पीछे)', false),
  ('voter_id', 'en', 'Voter ID card', true),
  ('voter_id', 'hi', 'मतदाता पहचान पत्र', false),
  ('pan_card', 'en', 'PAN card', true),
  ('pan_card', 'hi', 'पैन कार्ड', false),
  ('driving_licence', 'en', 'Driving licence', true),
  ('driving_licence', 'hi', 'ड्राइविंग लाइसेंस', false),
  ('pm_vishwakarma_certificate', 'en', 'PM Vishwakarma certificate or ID card', true),
  ('pm_vishwakarma_certificate', 'hi', 'पीएम विश्वकर्मा प्रमाणपत्र या पहचान पत्र', false),
  ('samaj_letter', 'en', 'Letter from a samaj or community organisation', true),
  ('samaj_letter', 'hi', 'समाज या सामुदायिक संगठन का पत्र', false),
  ('caste_certificate', 'en', 'Caste certificate', true),
  ('caste_certificate', 'hi', 'जाति प्रमाणपत्र', false),
  ('skill_certificate', 'en', 'Skill or training certificate (ITI etc.)', true),
  ('skill_certificate', 'hi', 'कौशल या प्रशिक्षण प्रमाणपत्र (आईटीआई आदि)', false),
  ('work_reference', 'en', 'Work reference or experience letter', true),
  ('work_reference', 'hi', 'काम का संदर्भ या अनुभव पत्र', false)
) AS v(code, locale, name, is_reviewed) ON v.code = e.code;
