# Essai Internet gratuit — Steam 480

## Paquets construits le 29 septembre

- [Mac Apple Silicon](../artifacts/builds/20260929T111432Z-135341d3/macos/WerewolfPhase01.tar.gz)
- [Windows x64](../artifacts/builds/20260929T111432Z-135341d3/windows/WerewolfPhase01.zip)
- Build commun : `20260929T111432Z-135341d3`. Empreintes et manifestes dans ce dossier, vérification complète des deux paquets passée.

Cette version de développement utilise SpaceWar (App ID 480). Elle ne publie pas le jeu sur Steam et ne demande aucun paiement Steam Direct. L'hôte doit rester dans la partie.

## Pour jouer entre amis

1. Installer Steam, se connecter avec un compte différent par joueur et s'ajouter comme amis Steam.
2. Utiliser tous les paquets Mac/Windows du même dossier de build (liens ajoutés après construction).
3. Décompresser entièrement le paquet. Sur Mac, ouvrir WerewolfPhase01.app ; sur Windows, WerewolfPhase01.exe en gardant son dossier Data et les DLL à côté.
4. Lancer le jeu AVANT d'accepter une invitation Steam : l'App ID partagé 480 peut sinon lancer SpaceWar au lieu de notre exécutable.
5. Hôte : Créer un salon → pseudo → Connexion Steam → Créer le salon.
6. Dans le salon, faire défiler la colonne de droite jusqu’à « Invitation », puis « Inviter mes amis Steam ». Si la fenêtre Steam n'apparaît pas, « Voir mes amis dans le jeu » puis cliquer sur l'ami à inviter.
7. Invité : accepter l'invitation Steam ; le jeu ouvre Rejoindre avec le code. Entrer son pseudo puis rejoindre.
8. Il faut 6 à 12 joueurs pour lancer les règles normales. À deux, on peut vérifier l'admission, le chat, les avatars et le vocal du salon.

Le code WG480 désigne un salon PRIVÉ. Le copier ne remplace pas une invitation Steam autorisée. Aucun port de box à ouvrir. L'absence de Steam ou de connexion affiche une erreur ; le mode « réseau direct » reste un outil LAN/diagnostic distinct.

## Ce qui est préservé

Référence : docs/REFERENCE-LOUPGAROU.md puis docs/reference-plugin/04-visibilite-chats-et-interactions.md §§1–6,10. Rôles/votes/pouvoirs et informations privées restent calculés par l'hôte et projetés par destinataire. Aucun rôle secret ne figure dans les métadonnées Steam. Identité Steam issue du transport et appartenance au salon vérifiées. Départ de l'hôte : interruption, sans migration improvisée. La voix demeure une adaptation Unity avec droits et files bornées.

## Vérification et limites

Tests de règles/protocole : 158 passés (`artifacts/tests/20260929T111355Z-f71299ad`). Tests de salons/menus : 35 passés (`20260929T110909Z-923ef0dd`). Tests vocaux réseau : 12 passés (`20260929T111042Z-5a376521`). Ces chiffres ne prouvent pas une partie sur Internet.

**Essai réel sur Mac réussi :** bibliothèque native chargée, Steam initialisé avec le compte connecté, salon privé 480 créé, session `Joined`, puis salon fermé. Rapport `artifacts/steam/20260929/smoke.json`, capture `steam-menu.png`. Aucun ami invité automatiquement. Le contrôle vérifie le compte/lobby natif, pas une liaison P2P entre deux comptes. Windows compilé et paquet vérifié, pas exécuté ici.

Essai deux comptes/deux réseaux, partie humaine 6–12, microphones réels et exécution Windows restent à valider avec les participants. Les builds locaux sont signés ad hoc sur Mac, pas notarisés avec un certificat développeur Apple ; l'ouverture sur un autre Mac est à vérifier. Ne pas désactiver globalement Gatekeeper.

## Dépendance

Steamworks.NET 2025.164.1, commit c21a8f0e31c56ae8707130967faf491f7dd7c0d8, paquet embarqué dans Unity/Packages/com.rlabrecque.steamworks.net. Licence et fichiers natifs fournis conservés. Bibliothèque macOS inspectée : arm64 + x86_64 ; version Windows x64 incluse.

Sources : [exemple Valve SpaceWar](https://partner.steamgames.com/doc/sdk/api/example), [salons Steam](https://partner.steamgames.com/doc/api/ISteamMatchmaking), [transport Steam](https://partner.steamgames.com/doc/api/ISteamNetworkingSockets), [Steamworks.NET](https://github.com/rlabrecque/Steamworks.NET/tree/2025.164.1).
