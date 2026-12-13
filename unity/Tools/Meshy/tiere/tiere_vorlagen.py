"""Beschreibungen der Tiervorlagen (ElevenLabs, gpt-image-2.5-sunburst, 1:1, 1K, medium, Stil: Mann_01-Modellblatt).
Je Tierart vier Figuren: <Art>_M / <Art>_W (ausgewachsen, männlich/weiblich), <Art>_Jung_M / <Art>_Jung_W (Jungtier).
python3 tiere_vorlagen.py  -> druckt Name und vollständigen Prompt
"""
VIER = ("Neutral standing pose, all four legs straight, visible and slightly apart, head up, mouth closed, tail relaxed.")
VOGEL = ("Neutral standing pose on both legs, wings folded against the body, legs and feet clearly visible, beak closed.")

TIERE = {
 # ------------------------------------------------------------ Mammut
 "Mammut_M": ("an adult woolly mammoth bull, huge and massive, high domed head, steeply sloping back with a shoulder hump, long shaggy dark reddish-brown fur hanging in angular shards down to the knees, very long ivory tusks curving up and inward in a spiral, small furry ears, trunk hanging down almost to the ground", VIER),
 "Mammut_W": ("an adult woolly mammoth cow, clearly smaller and slimmer than a bull, lower head dome, shorter and thinner gently curved ivory tusks, long shaggy reddish-brown fur slightly lighter than the bull, small furry ears, trunk hanging down", VIER),
 "Mammut_Jung_M": ("a young woolly mammoth calf about one year old, a little bull, small and stocky with a round body, big head compared to the body, thick fluffy light reddish-brown fur, two tiny tusk stubs just visible, short trunk, short sturdy legs", VIER),
 "Mammut_Jung_W": ("a young woolly mammoth calf about one year old, a little cow, small and stocky with a round body, big head compared to the body, thick fluffy light reddish-brown fur, no visible tusks, short trunk, short sturdy legs", VIER),
 # ------------------------------------------------------------ Rentier
 "Rentier_M": ("an adult male reindeer bull, large sweeping asymmetric antlers with a flat brow shovel over the face, thick white neck mane, grey-brown body, pale belly, dark legs with broad hooves, short tail", VIER),
 "Rentier_W": ("an adult female reindeer cow, smaller and slimmer than the bull, thin small branched antlers, light neck mane, grey-brown body, pale belly, dark legs with broad hooves", VIER),
 "Rentier_Jung_M": ("a young reindeer calf, a little male, small with long thin legs, plain dark brown fluffy fur with a lighter belly, two tiny furry antler knobs on the head, big dark eyes", VIER),
 "Rentier_Jung_W": ("a young reindeer calf, a little female, small with long thin legs, plain dark brown fluffy fur with a lighter belly, no antlers, big dark eyes", VIER),
 # ------------------------------------------------------------ Hirsch
 "Hirsch_M": ("an adult male red deer stag of the European ice age. Large branched antlers with many tines, a shaggy darker neck mane, reddish-brown body, cream belly and a cream rump patch, slim strong legs with dark lower legs and small dark hooves", VIER),
 "Hirsch_W": ("an adult female red deer hind, no antlers, slim long neck, large ears, smooth reddish-brown body, cream belly and cream rump patch, slim legs with dark lower legs and small dark hooves", VIER),
 "Hirsch_Jung_M": ("a young red deer fawn, a little male, small with long thin legs, reddish-brown fur with rows of white spots on the back and flanks, cream belly, big ears, two tiny bumps where antlers will grow", VIER),
 "Hirsch_Jung_W": ("a young red deer fawn, a little female, small with long thin legs, reddish-brown fur with rows of white spots on the back and flanks, cream belly, big ears, no antlers", VIER),
 # ------------------------------------------------------------ Wildpferd
 "Wildpferd_M": ("an adult wild horse stallion of the ice age steppe, stocky and strong, thick muscular neck, dun yellow-brown coat, dark short upright mane, dark dorsal stripe along the back, light mealy muzzle, dark lower legs, long dark tail", VIER),
 "Wildpferd_W": ("an adult wild horse mare of the ice age steppe, slimmer than a stallion with a thinner neck, dun yellow-brown coat, dark short upright mane, dark dorsal stripe, light mealy muzzle, dark lower legs, long dark tail", VIER),
 "Wildpferd_Jung_M": ("a young wild horse foal, a little colt, very long thin legs and a short body, fluffy light dun coat, short bristly dark mane, short fluffy tail, light muzzle", VIER),
 "Wildpferd_Jung_W": ("a young wild horse foal, a little filly, very long thin legs and a short body, fluffy pale dun coat slightly lighter than a colt, short bristly dark mane, short fluffy tail, light muzzle", VIER),
 # ------------------------------------------------------------ Wildschwein
 "Wildschwein_M": ("an adult wild boar, large and heavy front body, dark grey-brown bristly coat, high bristle ridge along the back, long snout, prominent curved white tusks, small ears, thin tail with a tuft", VIER),
 "Wildschwein_W": ("an adult wild sow, smaller than a boar, dark brown bristly coat, lower bristle ridge, long snout, no visible tusks, small ears, thin tail with a tuft", VIER),
 "Wildschwein_Jung_M": ("a young wild boar piglet, a little male, small and round, light brown fur with cream stripes running lengthwise along the body, short snout, small ears, short thin legs", VIER),
 "Wildschwein_Jung_W": ("a young wild boar piglet, a little female, small and round, light brown fur with cream stripes running lengthwise along the body, short snout, small ears, short thin legs", VIER),
 # ------------------------------------------------------------ Hase
 "Hase_M": ("an adult male mountain hare, standing on all four legs, long ears with black tips, grey-brown fur with a white belly, long hind legs, short white tail", VIER),
 "Hase_W": ("an adult female mountain hare, slightly larger and rounder than the male, standing on all four legs, long ears with black tips, warm brown fur with a white belly, long hind legs, short white tail", VIER),
 "Hase_Jung_M": ("a young leveret, a baby mountain hare, very small and fluffy, standing on all four legs, shorter ears with dark tips, soft grey-brown fur, big eyes", VIER),
 "Hase_Jung_W": ("a young leveret, a baby mountain hare, very small and fluffy, standing on all four legs, shorter ears with dark tips, soft warm brown fur, big eyes", VIER),
 # ------------------------------------------------------------ Hoehlenbaer
 "Hoehlenbaer_M": ("an adult male cave bear, huge and massive, steep domed forehead, high shoulder hump, thick shaggy dark brown fur in angular shards, big heavy paws with claws, very short tail, standing on all four legs", VIER),
 "Hoehlenbaer_W": ("an adult female cave bear, clearly smaller than the male, domed forehead, shoulder hump, thick shaggy medium brown fur, big paws with claws, standing on all four legs", VIER),
 "Hoehlenbaer_Jung_M": ("a young cave bear cub, a little male, small round and fluffy, big head, round ears, thick fluffy brown fur, big paws, standing on all four legs", VIER),
 "Hoehlenbaer_Jung_W": ("a young cave bear cub, a little female, small round and fluffy, big head, round ears, thick fluffy light brown fur, big paws, standing on all four legs", VIER),
 # ------------------------------------------------------------ Wolf
 "Wolf_M": ("an adult male ice age wolf, large and strong, broad head, thick grey fur with a darker saddle on the back, light cream belly and legs, pointed ears, long bushy tail", VIER),
 "Wolf_W": ("an adult female ice age wolf, slimmer and lighter than the male, narrower head, light grey fur with a darker back, cream belly and legs, pointed ears, long bushy tail", VIER),
 "Wolf_Jung_M": ("a young wolf pup, a little male, small and round with fluffy dark grey fur, big paws, short muzzle, half-raised ears, short fluffy tail", VIER),
 "Wolf_Jung_W": ("a young wolf pup, a little female, small and round with fluffy grey-brown fur, big paws, short muzzle, half-raised ears, short fluffy tail", VIER),
 # ------------------------------------------------------------ Hund
 "Hund_M": ("an adult male early stone age dog, medium sized, wolf-like but smaller with a shorter muzzle, tan and brown coat with a lighter chest, pricked ears, tail curled up over the back", VIER),
 "Hund_W": ("an adult female early stone age dog, medium sized and slimmer than the male, wolf-like with a shorter muzzle, light tan coat with a cream chest, pricked ears, tail curled up over the back", VIER),
 "Hund_Jung_M": ("a young puppy of an early stone age dog, a little male, small and chubby, fluffy tan fur, big paws, floppy half-pricked ears, short tail", VIER),
 "Hund_Jung_W": ("a young puppy of an early stone age dog, a little female, small and chubby, fluffy light cream-tan fur, big paws, floppy half-pricked ears, short tail", VIER),
 # ------------------------------------------------------------ Biber
 "Biber_M": ("an adult male Eurasian beaver, large and round-backed, thick dark brown fur, small ears, big orange front teeth, short legs with webbed hind feet, broad flat dark scaly paddle tail lying on the ground behind", VIER),
 "Biber_W": ("an adult female Eurasian beaver, slightly smaller, thick warm brown fur, small ears, orange front teeth, short legs with webbed hind feet, broad flat dark scaly paddle tail lying behind", VIER),
 "Biber_Jung_M": ("a young beaver kit, a little male, small and fluffy, dark brown fur, round head, tiny flat paddle tail, short legs", VIER),
 "Biber_Jung_W": ("a young beaver kit, a little female, small and fluffy, warm brown fur, round head, tiny flat paddle tail, short legs", VIER),
 # ------------------------------------------------------------ Otter
 "Otter_M": ("an adult male Eurasian otter, long slender body on short legs, sleek dark brown fur with a pale cream throat and chest, flat head with small ears and whiskers, long thick tapering tail", VIER),
 "Otter_W": ("an adult female Eurasian otter, smaller and slimmer than the male, sleek brown fur with a pale cream throat, flat head with small ears and whiskers, long tapering tail", VIER),
 "Otter_Jung_M": ("a young otter pup, a little male, small and fluffy, dark brown fur with a pale throat, round head, short legs, short tapering tail", VIER),
 "Otter_Jung_W": ("a young otter pup, a little female, small and fluffy, brown fur with a pale throat, round head, short legs, short tapering tail", VIER),
 # ------------------------------------------------------------ Vögel
 "Steinadler_M": ("an adult male golden eagle, dark brown plumage with golden feathers on the back of the head and neck, powerful hooked yellow-tipped dark beak, yellow feet with black talons, feathered legs", VOGEL),
 "Steinadler_W": ("an adult female golden eagle, larger and bulkier than the male, dark brown plumage with golden feathers on the head and neck, powerful hooked beak, yellow feet with black talons, feathered legs", VOGEL),
 "Steinadler_Jung_M": ("a young golden eagle chick, an eaglet, small and covered in fluffy white down with the first dark brown feathers on the wings, big dark hooked beak, yellow feet", VOGEL),
 "Steinadler_Jung_W": ("a young golden eagle chick, an eaglet, small and covered in fluffy white down with a few dark feathers coming through, big dark hooked beak, yellow feet", VOGEL),
 "Gans_M": ("an adult greylag gander, large goose with a long neck, grey-brown plumage with pale feather edges, white under the tail, thick orange beak, pink legs and webbed feet", VOGEL),
 "Gans_W": ("an adult greylag goose, female, slightly smaller and slimmer than the gander, grey-brown plumage with pale feather edges, white under the tail, orange beak, pink legs and webbed feet", VOGEL),
 "Gans_Jung_M": ("a young greylag gosling, small and fluffy, olive-yellow down with darker grey on the back, short dark beak, grey webbed feet", VOGEL),
 "Gans_Jung_W": ("a young greylag gosling, small and fluffy, pale yellow down with grey on the back, short dark beak, grey webbed feet", VOGEL),
 "Ente_M": ("an adult male mallard drake, glossy green head, thin white neck ring, chestnut-brown breast, light grey body, black curled tail feathers, yellow beak, orange webbed feet", VOGEL),
 "Ente_W": ("an adult female mallard duck, mottled brown and buff plumage, a dark stripe through the eye, orange and brown beak, orange webbed feet, a small blue wing patch", VOGEL),
 "Ente_Jung_M": ("a young mallard duckling, small and fluffy, dark brown down with yellow face, belly and spots on the back, small dark beak, grey-orange webbed feet", VOGEL),
 "Ente_Jung_W": ("a young mallard duckling, small and fluffy, brown down with pale yellow face and belly and yellow spots on the back, small dark beak, grey-orange webbed feet", VOGEL),
}

def prompt(name):
    was, pose = TIERE[name]
    return ("Low-poly 3D game model sheet for image-to-3D. Subject: %s. "
            "Style: same low-poly render style as the reference image, large clearly visible flat-shaded triangle facets, soft studio light, plain cream background, soft contact shadows. "
            "Layout: 2x2 grid, the same animal at the same scale: top left front view, top right left side profile (head left), bottom left back view, bottom right right side profile (head right). "
            "%s No humans, props, text, labels, ground plane, frames or grid lines." % (was, pose))

# Hirsch_M (Probebild) lief noch mit der längeren Fassung derselben Vorgaben.

if __name__ == "__main__":
    import json; print(json.dumps({n: prompt(n) for n in TIERE}, ensure_ascii=False, indent=1))
