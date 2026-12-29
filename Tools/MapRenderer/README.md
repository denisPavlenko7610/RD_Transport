# Map renderer

Source of the pre-rendered art in `Assets/_Project/Art`. `world.js` holds the territories, vehicles, and goods, and
`shot.html` renders one picture chosen by its query string. three.js 0.170 (MIT) loads from jsDelivr, so rendering needs
a network connection.

Open the page in a Chromium browser with `--headless=new --allow-file-access-from-files --window-size=W,H
--default-background-color=00000000 --virtual-time-budget=20000 --screenshot=out.png`, and crop the result to `w` × `h`.
Make the window 60 px wider and 140 px taller than the picture.

| Picture | Query |
|---|---|
| Map of a phase (`t` = dawn, day, dusk, night) | `w=4096&h=2304&t=day&k=coast&o=36&p=-4,100,102&l=-4,0,2&clean&hl=-1&ms=4&sh=95` |
| 16 directions of a vehicle | `w=1024&h=1024&m=sheet&s=d16&v=van&o=3.4&cols=4&ch=256` |
| Shop pictures | `w=2048&h=768&m=sheet&s=iso&vl=van,box,reefer,electric,semi,express,flatbed,coldsemi&cols=4&ch=384` |
| Goods | `w=1024&h=768&m=sheet&s=pallet&gl=imports,grain,tools,paper,salt,seafood,dairy,produce,ceramics,glass,machine&cols=4&ch=256` |

Half-height of a vehicle cell (`o`): van and express 3.4, electric 5, box 5.2, reefer and flatbed 5.6, semis 8.6 with
384 px cells. After a map render, `document.body.dataset.map` holds the town positions for `Region` and the road center
lines for `UI/Resources/Maps`. The night picture is brightened with gamma 0.84, and maps are saved as JPEG at quality 93.
