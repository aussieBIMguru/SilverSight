# SilverSight: Looks

*Version 0.2 · 23 Dec 2026 · Who appears in each mission and what they wear. Asked for by Gavin (23 Dec 2026): "more NPC/guard looks and types, possibly a woman in dress base ... so not everyone is a dude", and "look at mission and campaign and plan the looks to suit and cover all of those levels". **A plan: nearly all of it is still to be drawn.** What exists is marked ✔ (the five outfits, two faces and the hard hat marked in R12 have been seen once, in a still). Changes nothing in `STORY.md` or `CAMPAIGN.md`; where it guesses at a person the story doesn't describe, it says so.*

> Act Two's people are listed in [`ACT2.md`](ACT2.md) §5 and are made from the same four choices as below.

## 1. The idea

A person on screen is four choices, each made by name:

| Choice | What it is | How many are planned |
|---|---|---|
| **Body** | The skeleton's proportions and which shaped parts it has | 2: **man** ✔ and **woman** ✔ |
| **Outfit** | A texture for each part (torso, arms, legs, feet), and whether the body wears a **skirt** part, a **coat** part or neither | about 35 |
| **Head** | A face texture and a hair texture | 12 faces, 8 hairs |
| **Hat** | A shaped part on the head, or none | 12 |

So a level says "woman, evening dress in green, face 3, dark hair up, no hat", and the same four choices give a man in overalls and a hard hat. A new person is a new row of data, not new code, unless they need a new shaped part.

**Shaped parts beyond the plain body:** the skirt (knee or ankle length, one part that hangs from the hips and is hit as legs), the long coat's skirts (the same part, open at the front), and hats. Everything else is paint.

**Told apart at a glance.** At the picture's size a person is a silhouette and two or three colours. Each *role* gets its own silhouette or colour before it gets detail:

| Role | Read by |
|---|---|
| Guard | Uniform colour of the place, cap or helmet, a gun held |
| Officer | A peaked cap and a lighter or darker coat than his men |
| Civilian | No hat or a soft one, bright or pale clothes, empty hands |
| Hostage | A civilian or crew outfit, kneeling or sitting, hands behind |
| Named cast | One thing nobody else has: Corvane's hat, Varrick's white jacket, Ellery's grey hair, the Meridian man's cufflinks |

## 2. Who appears where

Roles: **G** guard, **O** officer, **C** civilian, **H** hostage, **N** named. Outfit names are §3's.

| # | Mission | Who | Body | Outfit, hat |
|---|---|---|---|---|
| Rig | **Halcyon Platform** | Rig guards G | man | `guard_grey` ✔, cap ✔ |
| | | Rig officer O | man | `officer_olive` ✔, peaked cap |
| | | Crew held hostage H | man, woman | `overalls_orange` ✔, hard hat ✔ |
| | | Rig doctor, cook C | woman, man | `coat_white` ✔; `shirt_apron` |
| 1 | **Barracks** | Winter sentries G | man | `greatcoat_grey`, fur cap |
| | | Barracks soldiers indoors G | man | `guard_grey` ✔, cap ✔ |
| | | The commandant O | man | `officer_grey`, peaked cap |
| | | Radio clerk, cook C | man | `shirt_braces`; `shirt_apron` |
| 2 | **Night Train** | Boarding soldiers G | man | `greatcoat_grey`, fur cap |
| | | Their officer O | man | `officer_grey`, peaked cap |
| | | Conductor, steward C | man | `rail_navy`, round cap; `waiter_white` |
| | | Passengers C | man, woman | `suit_brown`, `overcoat_dark`, trilby; `travel_dress`, `coat_plum`, small hat |
| 3 | **Vienna** | Corvane N | man | `suit_grey_fine`, **his hat** |
| | | The contact N | man | `overcoat_dark`, trilby |
| | | Hired guns G | man | `jacket_leather`; `overcoat_dark` |
| | | Police G | man | `police_green`, shako-less peaked cap |
| | | People on the quay C | man, woman | `suit_brown`, `overcoat_dark`; `day_dress`, `coat_plum`, headscarf |
| 4 | **Safe House** | Attackers, three waves G | man | `jacket_leather`; `overcoat_dark`; last wave `guard_black`, balaclava |
| | | The caretaker H/C (*the story gives no description: an old man is a guess; could as well be a woman*) | man | `cardigan`, bald with glasses |
| 5 | **Embassy** | Embassy guards G | man | `dress_uniform_blue`, peaked cap |
| | | Plain-clothes security G | man | `dinner_black` (told from guests by an earpiece and no drink) |
| | | Guests C | man, woman | `dinner_black`; `evening_dress` in green, red, midnight blue, hair up |
| | | Waiters, maids C | man, woman | `waiter_white`; `maid_black` |
| | | The ambassador N | man | `dinner_black`, a sash |
| | | Varrick N | man | **`dinner_white`**: the only white jacket in the room |
| | | The Meridian man N | man | `dinner_black`, grey hair, **cufflinks with the symbol** |
| 6 | **The Archive** | Registry night guards G (**your own side: nobody may be killed**) | man, woman | `registry_blue`, cap |
| | | Night clerks, cleaners C | man, woman | `shirt_braces`; `blouse_skirt`; `overalls_grey` |
| | | Odette Marsh N (seen at her desk and heard, on Gavin's word of 24 Dec 2026) | woman | `blouse_skirt` in her own colour, red hair |
| 7 | **Shipyard** | Yard guards G | man | `rain_cape`, sou'wester |
| | | Spotters on the cranes G | man | `rain_cape`, hood up, a long rifle |
| | | Dockers C | man | `overalls_grey`, flat cap or hard hat |
| | | Hask, running N | man | `overcoat_dark`, bare head, grey moustache |
| 8 | **Jungle** | Camp soldiers G | man | `jungle_olive`, bush hat |
| | | Gun crews, the mast guard G | man | `jungle_olive`, steel helmet |
| | | The commandos (**no badges**) G | man | `commando_plain`, beret |
| | | Their sergeant N | man | `commando_plain`, beret, **a ring** |
| | | The scientists H | man, woman | `coat_white` |
| 9 | **Black Site** | Contractors G | man, woman | `guard_black`, cap, no badge |
| | | Other prisoners C | man | `prisoner_grey` |
| | | Hask N | man | `overcoat_dark` |
| 10 | **Observatory** | Mountain troops G | man | `parka_white`, hood and goggles |
| | | Uplink technicians C | man, woman | `coat_white` over `parka_white` legs |
| | | Maud Ellery N | woman | `tweed_suit` (jacket and skirt), an overcoat over it, **grey hair** |
| 11 | **The Lair** | Lair guards G | man, woman | `lair_teal`, open helmet |
| | | Monorail and reactor crew C | man, woman | `overalls_orange`, hard hat |
| | | Launch technicians H | man, woman | `coat_white`, a lair badge |
| | | Corvane N | man | `suit_grey_fine`, his hat on a hook until the fight |
| 12 | **Countdown** | Varrick's own guard G | man | `lair_black`, closed helmet |
| | | Control room staff C | man, woman | `lair_teal` without the helmet, headsets |
| | | Varrick N | man | **`suit_white`** |

**Women among the people who fight you:** Registry guards (6), contractors (9) and lair guards (11). Elsewhere the armies are of their time and place, and the women are civilians, staff, scientists, and two of the story's five named allies and enemies.

## 3. The outfits

About thirty-five, shared across missions as the level kits are (CAMPAIGN, "Building twelve without building twelve").

| Outfit | Parts beyond the plain body | Worn in |
|---|---|---|
| `guard_grey` ✔ | | Rig, 1 |
| `officer_olive` ✔ | | Rig |
| `officer_grey` | | 1, 2 |
| `greatcoat_grey` | coat skirts | 1, 2 |
| `guard_black` | | 4, 9 |
| `police_green` | | 3 |
| `dress_uniform_blue` | | 5 |
| `registry_blue` | | 6 |
| `rain_cape` | coat skirts, as a cape | 7 |
| `jungle_olive` | | 8 |
| `commando_plain` | | 8 |
| `parka_white` | | 10 |
| `lair_teal` | | 11, 12 |
| `lair_black` | | 12 |
| `overalls_orange` ✔ | | Rig, 11 |
| `overalls_grey` | | 6, 7 |
| `coat_white` ✔ | coat skirts | Rig, 8, 10, 11 |
| `shirt_braces` | | 1, 6 |
| `shirt_apron` | | Rig, 1 |
| `cardigan` | | 4 |
| `prisoner_grey` | | 9 |
| `rail_navy` | | 2 |
| `waiter_white` | | 2, 5 |
| `suit_brown` | | 2, 3 |
| `suit_grey_fine` | | 3, 11 |
| `suit_white`, `dinner_white` | (one painter, two cuts) | 5, 12 |
| `dinner_black` | | 5 |
| `overcoat_dark` | coat skirts | 2, 3, 4, 7, 9 |
| `jacket_leather` | | 3, 4 |
| **Women's:** `evening_dress` (three colours; green ✔) | **long skirt** | 5 |
| `day_dress`, `travel_dress` | knee skirt | 2, 3 |
| `coat_plum` | coat skirts | 2, 3 |
| `blouse_skirt` | knee skirt | 6 |
| `maid_black` | knee skirt | 5 |
| `tweed_suit` | knee skirt | 10 |

Overalls, white coats, the Registry, contractor and lair uniforms are worn by both bodies.

**Hats (12):** cap ✔, peaked cap, fur cap, steel helmet, bush hat, beret, hard hat ✔, trilby (Corvane's is its own colour), round rail cap, sou'wester, parka hood with goggles, lair helmet (open and closed).

**Heads:** faces `guard_a` ✔ and `guard_b` ✔, plus ten: four more men (older, moustached, bearded, glasses), five women (two ✔: `woman_a`, `woman_b`), and one grey-haired woman for Ellery. Hair: `brown` ✔, `dark` ✔, plus fair, red, grey, bald; and for the woman's body two shapes, **up** ✔ and **bobbed** ✔, each of which is a small shaped part.

## 4. What R12 builds of this

Enough to prove each new thing once, and to people the rig's mission:

| Built in R12 | Why |
|---|---|
| The woman's body | The second base, with hit zones that follow it |
| The skirt part, knee and long | Proves a shaped part beyond the body; the long one is `evening_dress` |
| `overalls_orange`, hard hat | The rig's crew, held hostage: men and women |
| `coat_white` | The rig's doctor: the first civilian |
| `evening_dress` | Gavin's own example, so the embassy can be peopled when it is built. On the rig she is a figure in the test bay, not a person in the mission. |
| Two women's faces, hair up and bobbed | So two women don't share one face |

Everything else waits for the mission that needs it and is drawn from this table.

## 5. Open, for Gavin

1. **Women among enemy guards** are planned in three missions (6, 9, 11), not in the armies of 1, 2, 7, 8 and 10. Say if you want them everywhere, or nowhere.
2. **The caretaker** (Mission 4) and **the rig's doctor** have no description in the story; they are guesses.
3. **Marsh** was written only in notes. **Answered 24 Dec 2026:** she is seen at her desk in the Archive, in teal with red hair, and she speaks (her own voice; `Voices.MarshVoice`).
4. Thirty-five outfits is the plan's size, not a promise: CAMPAIGN already names Shipyard and Observatory as the first to cut.
