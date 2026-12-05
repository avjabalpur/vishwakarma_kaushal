# Service Categories

**Status:** Approved list for the first build (2026-12-05)  
**Used by:** `backend/database/migrations/0011_reference_data.sql` → `categories` + `category_translations`

Two levels: a **trade** (top level, shown on the homepage) and the **services** inside it (what providers select and customers search for). Admins can add, rename, reorder or deactivate categories later without code changes.

> **Hindi names are drafts.** They are stored with `is_reviewed = false` and must be checked by a Hindi-speaking reviewer before being treated as final (`CLAUDE.md`: never ship machine translation as final).

| # | Trade (slug) | English | Hindi (draft) |
|---|---|---|---|
| 1 | `welding-fabrication` | Welding & Fabrication | वेल्डिंग और फैब्रिकेशन |
| 2 | `carpentry` | Carpentry | बढ़ई का काम |
| 3 | `electrical` | Electrical Work | बिजली का काम |
| 4 | `plumbing` | Plumbing | प्लंबिंग |
| 5 | `tiles-flooring` | Tiles & Flooring | टाइल्स और फ़र्श |
| 6 | `masonry` | Masonry (Mistri Work) | राजमिस्त्री का काम |
| 7 | `house-construction` | House Construction & Renovation | मकान निर्माण और मरम्मत |
| 8 | `painting` | Painting & Polishing | पेंटिंग और पॉलिश |
| 9 | `waterproofing` | Waterproofing | वॉटरप्रूफ़िंग |
| 10 | `pop-false-ceiling` | POP & False Ceiling | पीओपी और फ़ॉल्स सीलिंग |
| 11 | `aluminium-glass` | Aluminium, Glass & UPVC | एल्युमिनियम, कांच और यूपीवीसी |
| 12 | `blacksmith` | Blacksmith (Lohar) Work | लोहार का काम |
| 13 | `stone-sculpture` | Stone Work & Sculpture (Shilpi) | पत्थर और मूर्ति शिल्प |
| 14 | `metal-utensils` | Metal & Utensil Work (Kansara / Thathera) | बर्तन और धातु का काम |
| 15 | `jewellery` | Jewellery (Sunar) Work | सुनार का काम |
| 16 | `appliance-repair` | Appliance Repair & Installation | उपकरण मरम्मत और फ़िटिंग |

## Services in each trade

### 1. Welding & Fabrication
| Slug | English | Hindi (draft) |
|---|---|---|
| `gate-grill-fabrication` | Gate & grill fabrication | गेट और ग्रिल बनाना |
| `window-grill` | Window grills | खिड़की की ग्रिल |
| `railing-fabrication` | Staircase & balcony railings | सीढ़ी और बालकनी रेलिंग |
| `shed-roofing-structure` | Tin shed & roofing structures | टीन शेड और छत ढांचा |
| `rolling-shutter` | Rolling shutters (new & repair) | रोलिंग शटर (नया और मरम्मत) |
| `ss-fabrication` | Stainless steel fabrication | स्टेनलेस स्टील फैब्रिकेशन |
| `welding-repair` | Welding repair work | वेल्डिंग मरम्मत |

### 2. Carpentry
| Slug | English | Hindi (draft) |
|---|---|---|
| `furniture-making` | Furniture making | फ़र्नीचर बनाना |
| `furniture-repair` | Furniture repair | फ़र्नीचर मरम्मत |
| `doors-windows-wood` | Wooden doors & windows | लकड़ी के दरवाज़े और खिड़कियाँ |
| `modular-kitchen` | Modular kitchen | मॉड्यूलर किचन |
| `wardrobe-cupboard` | Wardrobes & cupboards | अलमारी और कबर्ड |
| `bed-sofa-making` | Beds & sofas | पलंग और सोफ़ा |
| `wooden-flooring-panelling` | Wooden flooring & wall panelling | लकड़ी का फ़र्श और पैनलिंग |
| `door-lock-fitting` | Locks, hinges & handles fitting | ताला, कब्ज़ा और हैंडल फ़िटिंग |

### 3. Electrical Work
| Slug | English | Hindi (draft) |
|---|---|---|
| `house-wiring` | House wiring (new & rewiring) | घर की वायरिंग |
| `switch-socket-board` | Switches, sockets & boards | स्विच, सॉकेट और बोर्ड |
| `fan-light-installation` | Fan & light installation | पंखा और लाइट लगाना |
| `mcb-distribution-board` | MCB & distribution board | एमसीबी और डिस्ट्रीब्यूशन बोर्ड |
| `inverter-battery` | Inverter & battery installation | इन्वर्टर और बैटरी लगाना |
| `earthing` | Earthing | अर्थिंग |
| `electrical-fault-repair` | Electrical fault repair | बिजली की खराबी ठीक करना |
| `cctv-doorbell` | CCTV & video doorbell installation | सीसीटीवी और डोरबेल लगाना |

### 4. Plumbing
| Slug | English | Hindi (draft) |
|---|---|---|
| `tap-leak-repair` | Tap & leakage repair | नल और लीकेज मरम्मत |
| `pipeline-fitting` | Pipeline fitting | पाइपलाइन फ़िटिंग |
| `bathroom-fittings` | Bathroom & sanitary fittings | बाथरूम और सैनिटरी फ़िटिंग |
| `water-tank` | Water tank installation & cleaning | पानी की टंकी लगाना और सफ़ाई |
| `motor-pump` | Water motor & pump | पानी की मोटर और पंप |
| `drain-blockage` | Drain & blockage cleaning | नाली और ब्लॉकेज सफ़ाई |
| `geyser-installation` | Geyser installation | गीज़र लगाना |

### 5. Tiles & Flooring
| Slug | English | Hindi (draft) |
|---|---|---|
| `floor-tiling` | Floor tiling | फ़र्श पर टाइल्स |
| `wall-tiling` | Wall tiling | दीवार पर टाइल्स |
| `bathroom-kitchen-tiling` | Bathroom & kitchen tiling | बाथरूम और किचन टाइल्स |
| `marble-granite-fitting` | Marble & granite fitting | मार्बल और ग्रेनाइट फ़िटिंग |
| `floor-polishing` | Floor & marble polishing | फ़र्श और मार्बल पॉलिश |
| `tile-repair-grouting` | Tile repair & grouting | टाइल मरम्मत और ग्राउटिंग |

### 6. Masonry (Mistri Work)
| Slug | English | Hindi (draft) |
|---|---|---|
| `brickwork` | Brickwork | ईंट की चिनाई |
| `plastering` | Plastering | प्लास्टर |
| `concrete-rcc` | Concrete & RCC work | कंक्रीट और आरसीसी का काम |
| `boundary-wall` | Boundary walls | चारदीवारी |
| `masonry-repair` | Cracks & masonry repair | दरार और चिनाई मरम्मत |

### 7. House Construction & Renovation
| Slug | English | Hindi (draft) |
|---|---|---|
| `complete-house-construction` | Complete house construction | पूरा मकान बनवाना |
| `foundation-work` | Foundation work | नींव का काम |
| `roof-slab` | Roof slab (lintel & lenter) | छत की ढलाई (लिंटर) |
| `house-extension` | Extra floor / room extension | अतिरिक्त मंज़िल / कमरा बनवाना |
| `house-renovation` | House renovation | मकान की मरम्मत और नवीनीकरण |
| `construction-contractor` | Construction contractor (thekedar) | निर्माण ठेकेदार |
| `demolition` | Demolition | तोड़-फोड़ का काम |

### 8. Painting & Polishing
| Slug | English | Hindi (draft) |
|---|---|---|
| `interior-painting` | Interior painting | अंदर की पुताई |
| `exterior-painting` | Exterior painting | बाहर की पुताई |
| `wall-putty` | Wall putty | वॉल पुट्टी |
| `texture-painting` | Texture & design painting | टेक्सचर और डिज़ाइन पेंटिंग |
| `wood-polish` | Wood polish | लकड़ी की पॉलिश |
| `metal-painting` | Grill & metal painting | ग्रिल और लोहे की पेंटिंग |

### 9. Waterproofing
| Slug | English | Hindi (draft) |
|---|---|---|
| `roof-waterproofing` | Roof waterproofing | छत की वॉटरप्रूफ़िंग |
| `bathroom-waterproofing` | Bathroom waterproofing | बाथरूम की वॉटरप्रूफ़िंग |
| `wall-seepage` | Wall seepage & damp treatment | दीवार की सीलन का इलाज |
| `water-tank-waterproofing` | Water tank waterproofing | पानी की टंकी की वॉटरप्रूफ़िंग |

### 10. POP & False Ceiling
| Slug | English | Hindi (draft) |
|---|---|---|
| `pop-ceiling` | POP ceiling | पीओपी सीलिंग |
| `gypsum-ceiling` | Gypsum false ceiling | जिप्सम फ़ॉल्स सीलिंग |
| `pop-cornice-design` | POP cornice & wall design | पीओपी कॉर्निस और दीवार डिज़ाइन |
| `pvc-ceiling` | PVC ceiling & wall panels | पीवीसी सीलिंग और पैनल |

### 11. Aluminium, Glass & UPVC
| Slug | English | Hindi (draft) |
|---|---|---|
| `aluminium-windows` | Aluminium windows & doors | एल्युमिनियम खिड़की और दरवाज़े |
| `upvc-windows` | UPVC windows & doors | यूपीवीसी खिड़की और दरवाज़े |
| `aluminium-partition` | Aluminium partitions | एल्युमिनियम पार्टीशन |
| `glass-fitting` | Glass & mirror fitting | कांच और शीशा फ़िटिंग |
| `mosquito-net` | Mosquito nets for windows | खिड़की की मच्छरदानी जाली |

### 12. Blacksmith (Lohar) Work
| Slug | English | Hindi (draft) |
|---|---|---|
| `agricultural-tools` | Agricultural tools making & repair | खेती के औज़ार बनाना और मरम्मत |
| `tool-sharpening` | Tool sharpening | औज़ार की धार लगाना |
| `iron-implements` | Iron boxes, trunks & implements | लोहे के बक्से, संदूक और सामान |
| `cart-trolley-repair` | Cart & trolley repair | गाड़ी और ट्रॉली मरम्मत |

### 13. Stone Work & Sculpture (Shilpi)
| Slug | English | Hindi (draft) |
|---|---|---|
| `idol-making` | Idol making | मूर्ति बनाना |
| `stone-carving` | Stone carving | पत्थर की नक्काशी |
| `temple-construction` | Temple construction & carving | मंदिर निर्माण और नक्काशी |
| `marble-inlay` | Marble inlay & stone decoration | मार्बल जड़ाई और पत्थर की सजावट |

### 14. Metal & Utensil Work (Kansara / Thathera)
| Slug | English | Hindi (draft) |
|---|---|---|
| `utensil-repair` | Utensil repair | बर्तन मरम्मत |
| `kalai-tinning` | Kalai (tinning) | बर्तनों पर कलई |
| `brass-copper-work` | Brass & copper work | पीतल और तांबे का काम |

### 15. Jewellery (Sunar) Work
| Slug | English | Hindi (draft) |
|---|---|---|
| `jewellery-making` | Jewellery making | आभूषण बनाना |
| `jewellery-repair` | Jewellery repair | आभूषण मरम्मत |
| `jewellery-polishing` | Jewellery cleaning & polishing | आभूषण सफ़ाई और पॉलिश |

### 16. Appliance Repair & Installation
| Slug | English | Hindi (draft) |
|---|---|---|
| `ac-service` | AC installation & service | एसी लगाना और सर्विस |
| `refrigerator-repair` | Refrigerator repair | फ़्रिज मरम्मत |
| `washing-machine-repair` | Washing machine repair | वॉशिंग मशीन मरम्मत |
| `ro-water-purifier` | RO water purifier service | आरओ वॉटर प्यूरीफ़ायर सर्विस |
| `cooler-repair` | Cooler repair | कूलर मरम्मत |

## Notes

- **16 trades, 86 services.** Homepage shows the trades; search and provider profiles use the services.
- Trades 12–15 are traditional Vishwakarma crafts (lohar, shilpi, kansara/thathera, sunar). They are included so artisans in these trades can register, even though they are less common in mainstream service apps.
- Icons are chosen during the design work (Lucide icon names stored in `categories.icon`).
- Changes to this list after launch are made by admins in the app; this file is the starting point only.
