---
phase: 04
plan: "05"
status: verified_locally
reviewed_at: 2026-09-26
---

> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.


# Présentation des cinq rôles — revue locale

Référence : `docs/REFERENCE-LOUPGAROU.md`, chapitre `04-visibilite-chats-et-interactions.md` §§1–2, 4–6 ; `04-CONTEXT` D-04/D-05 et `DECISION-SORCIERE-ACTION-DIRECTE`. Vue, identité et conversation restent séparées. Les dormeurs et la Petite Fille ne reçoivent pas d’accès visuel ; les morts gardent leur place, voient les vivants le jour et dorment la nuit. Les pouvoirs et votes s’exercent dans la scène, sans confirmation de potion.

Root et l’exécutant lisent personnellement `apple-design/SKILL.md`. La durée du voile est une adaptation Unity de présentation (D-04), indépendante des échéances et permissions ; elle ne vient pas des ticks d’aveuglement Minecraft.

## Constats de code

| ID | Constat | État et vérification |
|---|---|---|
| P01 | Le voile reprenait le ressort de menu et finissait bien avant les trois secondes prévues. | Corrigé dans `4cfe25a` ; RED métier `175822Z-488f18a8`, GREEN final `180750Z-045305a5`. |
| P02 | Basculer le mouvement réduit pendant un fondu, puis le désactiver, peut reprendre un ancien segment et faire reculer la luminosité. | Corrigé dans `4cfe25a` : segment terminé en mode réduit, régression true→false verte. |
| P03 | Après réception du résultat et fermeture de l’hôte, la navigation peut remplacer le verdict reçu par l’écran de perte réseau. | Corrigé dans `4cfe25a` ; RED métier `180203Z-cdebf216`, GREEN final. Avant verdict, l’interruption demeure et les anciennes actions sont refusées. |

## Revue visuelle terminée localement

Les composants de la refonte 03-07 restent la base. Le plan historique indique 560 px pour le panneau ; le contrat de refonte et l’implémentation autorisent les panneaux larges adaptatifs jusqu’à 720 unités. La hauteur primaire48 (minimum interactif44), livrée en03-07 et examinée en Player, est conservée. Ces dimensions sont alignées dans04-UI-SPEC : garder la hiérarchie commune et la lisibilité réelle aux trois échelles, sans restaurer les dimensions historiques.

Le pilote QA dispose d’un mode opt-in `--presentation-audit` : captures réelles du salon, de la carte, du résultat Voyante, des potions et des Murmures à 125 %, puis en contraste renforcé et mouvement réduit. Les parcours conservent leurs captures 100/150 %, actions réseau et contrôles clavier. Les secrets personnels sont expurgés avant écriture d’image ; cette expurgation ne remplace pas les assertions de confidentialité en mémoire.

Build Mac final `181109Z-f66315ac`, source `f156f53`, hash d’archive `7fe9bed4b3321eb3536caf7d36c5bf527e0e99711be64833ca0edd005218183a`. Probes PASS `181153Z-5b6eb1b6` (Sorcière960×540), `181208Z-4a815d0b` (Voyante), `181219Z-2635adf6` (Murmures1280×720 et960×540), `181300Z-82f53a3f` (douze places960×540).

Root inspecte notamment `witch-choice-100/125/125-contrast`, `witch-choice-150-bottom`, `seer-result-125/150`, `invite-carte-masquee-125/150`, `murmurs-received-125/150`, `salon-125` à6 et12, `vote-scene-change-150`. Navigation/chronologie restent séparées et visibles, boutons lisibles, Murmures sans composeur ni identité, textes reflués sans chevauchement. Le scroll des potions à150 % préserve l’accès aux deux potions et au retour.

Les probes vérifient le clavier125 % sur Voyante/Sorcière/Murmures, le clavier150 %/scroll à12 et les vraies actions réseau ;21 tests PlayMode ciblés passent. Aucun constat matériel ouvert. La scène artistique provisoire, les essais humains/Windows et l’approbation esthétique restent distincts.
