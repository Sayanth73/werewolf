# Tranche Steam 480 — 29 septembre 2026

Autorisation explicite : intégrer maintenant les essais Internet gratuits Steam, sans paiement ni publication. État : implémenté, builds et création réelle de salon Mac vérifiés ; recette P2P/humaine ouverte.

Référence : docs/REFERENCE-LOUPGAROU.md puis docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–6,10. Préserver autorité, projections privées, votes dans la scène, révocations et mort/déconnexion. Steam est une adaptation technique Unity ; aucune règle ni HUD en partie ne change.

1. Intégrer Steamworks.NET 2025.164.1, commit c21a8f0e31c56ae8707130967faf491f7dd7c0d8, paquet embarqué reproductible. Bibliothèque native inspectée : arm64 et x86_64 macOS, DLL Windows x64.
2. Réutiliser le pair cadré et ses files bornées sur un flux de messages Steam fiables ; conserver TLS direct pour les tests existants.
3. Salons privés, invitations Steam et validation du projet/protocole/membre authentifié avant admission. Un identifiant de salon ne remplace pas l'invitation Steam privée. Aucun rôle/vote privé dans les métadonnées.
4. Brancher la session et les menus existants sans nouvelle direction artistique. Maquettes HUD v01/v02 et DECISION-REFERENCE-VISUELLE restent prioritaires.
5. Tests régression TLS et cadrage, contrôle des erreurs Steam absent, builds Mac/Windows identiques ; compte rendu avec limites explicites.
6. Essai deux comptes et deux réseaux puis partie humaine 6–12 : reste une recette humaine si les comptes ne sont pas accessibles. Ne pas prétendre à une validation Internet sur la seule compilation.

Root possède Unity et Git ; sous-tâches bornées Sol : pair générique et service Steam. Aucun index/commit partagé.

## Livraison et vérifications

Voir docs/STEAM-TEST-GRATUIT.md et REPRISE-IA.md pour les paquets 20260929T111432Z-135341d3 et preuves. 158 EditMode,35 Lobby,12 VoiceNetwork passent. Création salon Steam native sur Mac réussie, puis fermeture. Deux comptes/deux réseaux, microphones réels et partie6–12 restent ouverts. Aucun rôle/vote privé ajouté aux métadonnées, règles et HUD inchangés.
