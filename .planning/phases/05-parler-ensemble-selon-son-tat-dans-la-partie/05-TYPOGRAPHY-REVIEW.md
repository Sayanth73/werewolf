> **Décision prioritaire du 28 septembre 2026 :** obligation Apple Design retirée pour tous les agents. Les mentions de ce skill ci-dessous sont historiques et ne doivent plus être exécutées. Les maquettes validées priment sur les anciens choix de style ; voir `.planning/DECISION-REFERENCE-VISUELLE-2026-09-28.md`.

# Revue intermédiaire — typographie et interface, 27 septembre 2026

Demande explicite du créateur : appliquer Apple Design aussi à la police, aux graisses, tailles et espacements. Lecture et application du skill apple-design §§1,3,14–16. Référence de fonctionnement : docs/REFERENCE-LOUPGAROU.md puis docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–6,8,10. Préserver les informations privées et la sélection dans la scène ; Sorcière Vie/Mort puis premier clic admissible selon DECISION-SORCIERE-ACTION-DIRECTE, sans confirmation.

## Source et corrections

- b6d32a9 : UiStyle privilégie les polices OS ; Helvetica Neue effectivement sélectionnée dans les tests Mac, Segoe UI en préférence Windows (runtime Windows non essayé). LegacyRuntime est un secours, aucun fichier de police redistribué. Rôles titre/section/corps/aide déterminés avant mise à l’échelle ; glyphes français vérifiés. Base partagée avec PreviewControls, menus, HUD et repères.
- d8ac298 : réessai micro en un geste, hauteur des libellés dynamiques recalculée sans reconstruire le menu ni perdre le focus. VoiceUi11/11 et cycle7/7, XML222351Z-730dd022 et222405Z-e509d687 inspectés par root.
- 97daf72 : après échec réel du build222516Z-e376e917, déclaration d’usage du micro dans le réglage Unity partagé AVANT la compilation Mac. Le setter est exposé sous PlayerSettings.iOS ; le précontrôle Mac le lit aussi. Le plist final et la signature restent vérifiés. Unity normalise la sérialisation de cette chaîne française sans changer sa valeur.
- 6bf91c6 : le statut micro recouvrait l’indication de cible à150%. Déplacement dans le coin inférieur droit, indication de cible conservée à gauche. Correction inspectée dans les captures suivantes.
- d21dc0c : macOS avait produit des PNG3024×1898 malgré une demande960×540. La preuve222754Z-be2b9cb7 est donc INVALIDÉE pour la petite fenêtre. Le pilote QA impose maintenant la résolution réelle au démarrage et le runner vérifie chaque en-tête PNG. Son self-test et le rejet de l’ancienne capture passent.

## Build et preuves réellement inspectées

Build Mac intermédiaire : artifacts/builds/20260926T223048Z-cbef82be/macos. Source runtime d21dc0c, avec la normalisation Unity de la chaîne ProjectSettings. Archive SHA256 a6b3995798df0eff573c9b04b8cfa1e6aa61d9f290718f0cfb2582d23230192d ; build/signature/plist réussis.

| Sonde | Résolution vérifiée sur tous les PNG | Résultat et inspection root |
|---|---|---|
| artifacts/game/20260926T223144Z-d9dcbfb6/witch-host |1280×720|PASS, deux Players PID96142/96145,6TLS,23captures. Ouverts : witch-choice-100.png, witch-choice-150-top.png, witch-target-150.png.|
| artifacts/game/20260926T223118Z-1ab7d7ef/witch-host |960×540|PASS, deux Players PID96090/96099,6TLS,23captures. Ouverts : witch-choice-150-top.png, witch-choice-150-bottom.png, witch-target-150.png.|

Les chemins de PNG sont sous host-captures pour chaque sonde. Titres, accents et boutons lisibles ; interlignes conservés selon le rôle ; contenu long défilant ; cible, indication d’action et micro désormais séparés dans les scènes inspectées. Les rapports confirment le premier clic Sorcière et les audiences privées, sans nouvelle confirmation. Une capture1280 antérieure222706Z-38a4f4d3/witch-choice-100.png a été montrée au créateur ; son menu est identique, mais ses scènes précèdent la correction du chevauchement.

## Limites explicites

Cette revue porte sur la typographie commune et ce parcours Sorcière. Elle ne clôture PAS la revue des états vocaux, des réglages et erreurs injectées : couverture finale05-08. Pas de microphone physique, popup OS, runtime Windows, qualité acoustique ou approbation esthétique du créateur. Les phases2–5 restent en autonomie ; poursuivre05-07 puis05-08.
