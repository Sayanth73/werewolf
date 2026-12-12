# Loup détaillé — raccord des animations, 29 septembre 2026

## Demande et référence à préserver

Le créateur demande les mêmes mouvements que le villageois : regard, corps qui accompagne, petits pas, posture vivante, gestes et bouche liée à la parole. Pendant la vérification, il signale que le pointage entraîne la jambe.

Référence fonctionnelle : `docs/REFERENCE-LOUPGAROU.md`, puis `docs/reference-plugin/03-roles-loups-et-solitaires.md` §2 et `04-visibilite-chats-et-interactions.md` §§1–2,4–5,8. L’apparence loup est privée entre alliés pendant la nuit ; elle ne change ni la place logique, ni le ciblage, ni les permissions vocales. L’animation anatomique et le vocal sont des adaptations Unity.

## Implémentation

- `StandingWolf.prefab` conserve le corps détaillé de 1 493 564 triangles, les yeux v03, la cavité et la langue. Aucun décimateur ajouté.
- `WolfMotionRetarget` réutilise le villageois comme pilote invisible de `StandingMotion` et `AvatarExpression`. Le loup est un objet frère : les recherches d’os, les contrôles et les calculs de l’avatar d’origine ne sont pas contaminés.
- Les poses de repos sont lues depuis les bindposes. Le bassin est transféré en espace métrique pour tenir compte des conteneurs FBX à l’échelle 100. La colonne du loup rassemble les deux segments correspondants du villageois.
- Les membres digitigrades suivent les contacts du pilote, avec résolution cuisse/jambe/jarret. La place logique ne bouge pas.
- Les trois formes `MouthOpen` reçoivent la même enveloppe vocale autorisée que le villageois. Cela ne crée pas de phonèmes ni de mouvement indépendant des yeux.
- `RoleAppearance` remplace l’ancien accessoire de tête par le modèle complet seulement lorsque la vue locale l’autorise. Retour du villageois au jour/perte de visibilité/mort/déconnexion.

## Correction du pointage

L’ancien skinning de prototype autorisait les os du bras et de la jambe dans une zone commune, puis copiait ces poids par proximité sur le maillage détaillé. La montée du bras tirait donc certains sommets de cuisse.

`tools/blender/fix_wolf_limb_weights_v04.py` sépare les enveloppes des avant-bras/mains et des cuisses dans la zone mesurée au repos. Les poids sont renormalisés sans modifier la géométrie. 136 921 sommets sont réaffectés ; le masque inférieur contrôlé ne contient plus d’influence de bras. Source modifiable : `art/blender/loup-rig-v04/loup-rig-v04.blend`, rapport `weight-repair.json`. Les versions précédentes restent disponibles.

La démonstration attend aussi la fin du retour de rotation avant le pointage, pour ne pas confondre un pas de rotation avec un effet du geste.

## Vérifications

- Tests PlayMode `WolfMotionTests` : 3/3 réussis, `artifacts/tests/20260929T073002Z-43d7209b/results.xml`. Confidentialité de l’apparence ; bouche ; tête ; deux pas et retour ; pointage sans pas et contacts à moins de 1,5 cm ; station immobile.
- Régression géométrique : un bras levé à 70° ne déplace pas les sommets contrôlés de la cuisse de plus de 1 mm. La capture Player `artifacts/art/wolf-integration-v01/movie-v04/personnage-parole-gestes.mp4` montre le pointage isolé vers 15 secondes ; la bande étirée entre bras et cuisse observée dans le premier essai a disparu. Le loup reprend aussi les rotations/pas, oui/non et bouche. Cette preuve a été capturée avec le build `20260929T072248Z-e19d974d`, dont le runtime et les assets sont inchangés dans le build final ; seul le parcours QA de capture du jour est ajouté ensuite.
- La capture utilise une parole synthétique préenregistrée, pas un nouveau test réseau avec microphone humain.
- Modèle lourd conservé à la demande du créateur ; aucune certification de performances à douze loups, ni nouvelle recette Windows.

## Livraison locale

Build Mac arm64 : `artifacts/builds/20260929T073041Z-7ae2763a/macos/WerewolfPhase01.app`. Archive SHA-256 `00c8a986ce0a9b1ced540c03ba474ff71a1e7015884a5b8f9bf14812791271cb`. Les sources non suivies par Git sont aussi empreintées dans `artifacts/art/wolf-integration-v01/source-manifest.json`.

Premier parcours de capture HUD : nuit et apparence observées, puis arrêt sur « village vote rejected ». Ce parcours global ne doit pas être présenté comme réussi. Un parcours ciblé `--qa-wolf-appearance` contrôle la disparition du modèle à l’aube avant de manipuler les votes diurnes ; il ne change pas les règles du jeu.

Contrôle ciblé final réussi sur six sessions TLS locales : `artifacts/art/wolf-integration-v01/appearance-final/`. `wolves-100.png` montre Jules sous l’apparence détaillée réservée au destinataire loup ; `day-restored.png` montre son retour en villageois à l’aube. Le résultat générique du banc mentionne aussi votes/pouvoirs, mais cette passe ne revendique que le cycle d’apparence et les actions réellement exécutées avant ce point. Aucun loup actif après l’aube, vérifié dans le Player. Revue visuelle effectuée sur les images de pointage et les captures nuit/jour ; avis artistique du créateur encore ouvert.
