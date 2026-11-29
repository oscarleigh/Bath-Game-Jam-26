# Placeholder assets

Art and sound generated as stand-ins. Replace the file in place (same name, same folder) and every reference keeps working.

| File | Used by | Notes |
|---|---|---|
| `Assets/Sprites/AttackSprites/poison_cloud.png` | Poison Cloud weapon (`Definitions/Attacks/PoisonCloud.asset` > Cloud Sprite), and the icon on all 7 poison upgrades | Any size works: the cloud is scaled to its hit area from the sprite's width, so keep the cloud filling the image edge to edge. Tint/see-through is set by Cloud Color on the weapon asset. |
| `Assets/Sprites/AttackSprites/icicle.png` | Icicle weapon (`Definitions/Attacks/Icicle.asset` > Icicle Sprite), and the icon on all 7 icicle upgrades | Draw it pointing RIGHT. It's scaled to Icicle Length on the weapon asset, so any size works. The hitbox is Hit Radius and doesn't change with the picture. |
| `Assets/Sprites/AttackSprites/tornado.png` | Punch ultra Tornado (`Definitions/Attacks/Punch.asset` > Tornado Sprite) | Scaled to Tornado Radius. Drawn upright; it wobbles in code. |
| `Assets/Sprites/AttackSprites/meteor.png` | Fireball ultra Meteor Strike, the falling rock (`Fireball.asset` > Meteor Sprite) | Falls from the upper right, so a tail pointing up-right reads best. Scaled to Meteor Size. |
| `Assets/Sprites/AttackSprites/meteor_shadow.png` | Fireball ultra Meteor Strike, the warning circle under the Player (`Fireball.asset` > Meteor Shadow Sprite) | Fill the image edge to edge: it's scaled to the blast radius, so the edge shows exactly what gets hit. |
| `Assets/Sprites/AttackSprites/hailstone.png` | Icicle ultra Hailstorm (`Icicle.asset` > Hail Sprite) | Scaled to Hail Size. |
