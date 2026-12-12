# Audio synthétisé — v02

Générateur : `tools/audio/generate_soundscape.py` (graine fixe 290926). Tous les sons sont des oscillateurs et des bruits filtrés générés localement, sans échantillon téléchargé, banque ou service payant. `Unity/Assets/Resources/Audio/` contient les WAV mono PCM16 à 22 050 Hz. `asset-report.json` mesure durée, crête, RMS et écart entre premier et dernier échantillon.

Référence à préserver : `docs/REFERENCE-LOUPGAROU.md` et `docs/reference-plugin/04-visibilite-chats-et-interactions.md` §§5, 8–10. Les choix de vote, les pouvoirs et les conversations privés ne sont audibles que par les destinataires autorisés. En particulier, le plugin supprime le bruit de frappe qui révélerait la sélection d'un voisin. La création de ces fichiers ne décide pas de leur routage : les effets de rôle et les gestes nocturnes doivent rester locaux/filtrés côté Unity. Les pas, froissements et craquements ne doivent pas signaler à des joueurs endormis quel rôle se réveille.

| Usage | Noms de ressources Unity |
| --- | --- |
| Ambiances et musique en boucle | `wind`, `fire`, `day`, `night`, `music-day`, `music-night` |
| Actions et phases déjà présentes | `vote`, `power`, `dawn`, `dusk`, `start`, `death` |
| Votes et tours | `vote-change`, `vote-cancel`, `turn`, `warning` |
| Rôles et fin | `seer`, `potion-life`, `potion-death`, `mayor`, `victory`, `defeat`, `draw` |
| Salon et interface | `join`, `leave`, `message`, `click`, `back`, `error`, `mic-on`, `mic-off`, `channel` |
| Vie du village | `creak`, `rustle`, `step` |

`soundscape-preview.mp3` est un montage synthétique de 42 secondes : jour vers nuit, baisse simulée de musique entre 9 et 13 secondes, puis quelques signaux contextuels espacés. Il ne constitue pas une capture du mix Unity. Les fichiers finaux demandent encore une écoute humaine et un essai en Player avec voix réelle avant validation artistique.

Reproduction : `python3 tools/audio/generate_soundscape.py`, puis `ffmpeg -y -i art/audio/soundscape-preview.wav -codec:a libmp3lame -qscale:a 3 art/audio/soundscape-preview.mp3`.
