/**
 * Other words people type for a trade or service, by its slug: who does the work ("plumber"), everyday names and Hindi
 * in both scripts. The names themselves always match, so they are not repeated. Never shown on the site.
 * The Hindi words are drafts until a Hindi-speaking reviewer has checked them.
 */
export const SEARCH_WORDS: Readonly<Record<string, readonly string[]>> = {
  // trades
  "welding-fabrication": ["welder", "fabricator", "वेल्डर"],
  carpentry: ["carpenter", "badhai", "barhai", "badhayi", "suthar", "mistri", "कारपेंटर", "मिस्त्री", "सुथार"],
  electrical: ["electrician", "bijli", "bijliwala", "इलेक्ट्रीशियन", "मिस्त्री"],
  plumbing: ["plumber", "nal", "प्लंबर", "नल", "मिस्त्री"],
  "tiles-flooring": ["tiler", "tile", "floor", "टाइल"],
  masonry: ["mason", "mistri", "mistry", "rajmistri", "raj", "मिस्त्री"],
  "house-construction": ["builder", "contractor", "thekedar", "makan", "ठेकेदार"],
  painting: ["painter", "putai", "rang", "whitewash", "पेंटर", "पुताई", "रंग"],
  waterproofing: ["leakage", "seepage", "damp", "सीलन"],
  "pop-false-ceiling": ["ceiling", "plaster of paris"],
  "aluminium-glass": ["aluminum", "glazier", "sheesha", "शीशा"],
  blacksmith: ["lohar", "ironsmith", "लुहार"],
  "stone-sculpture": ["sculptor", "shilpkar", "murtikar", "मूर्तिकार", "शिल्पकार"],
  "metal-utensils": ["bartan", "coppersmith", "कसेरा", "ठठेरा"],
  jewellery: ["jeweller", "jeweler", "jewelry", "goldsmith", "sonar", "ज्वेलर", "गहने"],
  "appliance-repair": ["technician", "mechanic", "मैकेनिक"],
  // services
  "gate-grill-fabrication": ["jali", "जाली"],
  "furniture-repair": ["chair", "table", "कुर्सी", "मेज़"],
  "doors-windows-wood": ["darwaza", "khidki"],
  "wardrobe-cupboard": ["almirah", "almari"],
  "bed-sofa-making": ["palang", "cot"],
  "house-wiring": ["wire", "तार"],
  "fan-light-installation": ["pankha", "bulb", "led", "tubelight", "chandelier"],
  "mcb-distribution-board": ["fuse"],
  "cctv-doorbell": ["camera", "कैमरा"],
  "tap-leak-repair": ["leak", "leaking", "faucet"],
  "bathroom-fittings": ["toilet", "basin", "shower", "commode", "washbasin"],
  "water-tank": ["tanki"],
  "drain-blockage": ["choke", "choked", "blocked", "sewer", "nali"],
  "geyser-installation": ["water heater"],
  "ac-service": ["air conditioner", "aircon"],
  "refrigerator-repair": ["fridge"],
  "ro-water-purifier": ["filter", "फ़िल्टर"],
};
