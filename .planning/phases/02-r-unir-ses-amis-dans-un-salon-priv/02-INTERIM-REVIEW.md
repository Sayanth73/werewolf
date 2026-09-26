# Revue intermédiaire du socle02-01

26 septembre2026 — orchestrateur Astra, lecture après livraison02-01, pendant exécution02-02. Corrections confiées à l’exécutant02-02 dont le plan couvre annulation/retry/saturation/UI. Aucun résultat de correction présumé ci-dessous ; clôturer avec ses preuves.

| Point | Constat avant02-02 | Résultat attendu |
|---|---|---|
| Ouverture réactive | HostAsync crée RSA synchroniquement sur threadUnity | Génération hors threadUI, attente affichable, annulation sans Joined tardif |
| IPv6 | Parser l’accepte, listener Any et TcpClient par défaut IPv4 | Connexion réelle ::1 et127.0.0.1 ou limite explicite avant promesse |
| Ancienne lecture | ReadUpstream utilise champ mutable jusque finally | Tâche possède son peer/token/génération ; ne ferme pas retry |
| Dispose pendant join | Attente synchrone LeaveAsync sur thread requis par Join | Fermeture/annulation idempotentes sans bloquer continuationUnity |
| Peers en attente | Hello mis en file Admit, puis purge CloseCore sans propriétaire du peer | Fermer aussi sockets/peers en attente ; aucun orphelin |
| Saturation | Remove/HostClosed ignorent Queue(false) ; purge compteurs sans même verrou | Nettoyage garanti, pas présencefantôme ni compteur négatif |
| Pseudo Unicode |24graphemes sans limite96octets du wire ; Normalize peutthrow | Validation cohérente bornée et UTF16 invalide refusé sans exception |

Le contrôle de capacité reste validé par vraies connexions. Quota par adresse du plan02-02 corrigé par root : seuls les échecs d’authentification sont comptés, pas les succès, pour permettre12amis derrière un NAT commun. Toutes les recommandations portent sur les contrats déjà retenus ; aucun changement produit supplémentaire.

## Clôture du plan02-02

Les corrections sont livrées par `52d1375` et `e2e491e`, avec les cas réseau/Unicode dans les suites citées au `02-02-SUMMARY.md`. Le parent a relu les XML : PlayMode27/27, puis menus5/5, capacité5/5 et protocole5/5 ; le scénario entre deux Players du build `20260926T050837Z-04923c85` passe dans `artifacts/multiplayer/20260926T050929Z-811b1d0e/result.json`.

Un défaut supplémentaire découvert entre les vrais Players a été corrigé : le bootstrap active `Application.runInBackground`, nécessaire à la progression du réseau lorsque l'hôte perd le focus. Le scénario vérifie annulation, nouvelle tentative, fermeture et réouverture.

Le parent a inspecté les captures desktop/150% et testé via CUA le clavier natif : accueil → rejoindre, saisie d'une invitation invalide, message d'erreur explicite, défilement automatique jusqu'à Retour et retour à l'accueil. Observations dans `root-native-keyboard.json` du même dossier. Cette revue clôt les constats intermédiaires ; la revue de phase après02-03 reste à faire. Aucun essai Windows, NAT/Internet ou partie humaine n'est déduit de ces preuves.
