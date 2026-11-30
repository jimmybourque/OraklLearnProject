# Plan d’exécution — CSHARP-056

## Objectif

Remplacer les clés de blobs de profils dérivées du seul nom d’utilisateur par une identité Entra immuable et contrôlée, sans perdre les données existantes ni rompre les traitements asynchrones.

**Décision retenue : breaking change.** Les blobs au format historique ne sont pas lus ni migrés par l’application. Les profils doivent être recréés sous le format canonique avant la mise en production de cette version.

La clé cible sera exclusivement dérivée des claims Entra `tid` et `oid` :

```text
user/{tenant-id-N}-{object-id-N}.json
```

`tenant-id` + `object-id` est l’identité stable d’un objet Entra dans son tenant. Les valeurs doivent être lues dans un jeton validé par l’application, puis validées comme GUID avant de former un chemin Blob. Le nom utilisateur ne participe plus au chemin, à l’identité ni à l’autorisation : il est conservé dans les métadonnées du blob de profil sous la clé `username`, pour identifier rapidement le dernier nom connu lors d’une investigation.

## Décision d’architecture à confirmer avant implémentation

Le nom d’utilisateur peut changer. Puisqu’il ne fait plus partie du chemin, un renommage Entra n’affecte jamais l’adresse du profil : le chemin est calculé directement et de manière déterministe depuis `tid` + `oid`; aucun index de résolution supplémentaire n’est requis.

Une création doit écrire le blob canonique de manière idempotente, avec concurrence gérée par `If-None-Match: *` ou un mécanisme équivalent. Un conflit de création signifie qu’un profil existe déjà pour le même couple `tid` + `oid` et ne doit jamais produire un second profil.

La métadonnée `username` contient le dernier nom connu, reçu d’un claim validé. Elle est créée avec le blob et mise à jour seulement lorsqu’elle diffère de la valeur courante. Sa mise à jour doit préserver les autres métadonnées applicatives et utiliser l’ETag afin de ne pas écraser une écriture concurrente du profil.

## Phase 1 — Cartographie exhaustive, sans modification fonctionnelle

1. Rechercher tous les appels qui dérivent une clé de profil ou de contenu utilisateur : `RemoveNonAlphanumeric`, `Replace("@", ...)`, `ProfileStorage_UserPrefix`, `UserId`, `profileId`, `storageId`, `Username` et concaténations `*.json`.
2. Établir une matrice « producteur → transport → consommateur → lecture/écriture Blob » couvrant : API, AdminAPI, Catalog si applicable, Generator.Host, Indexer, RevisionProject.Core, jobs Service Bus, traces, collections, livres, examens et caches.
3. Distinguer les identifiants de profil des identifiants de ressources métier. Aucun changement de clé de profil ne doit modifier la propriété d’un livre, d’un examen, d’un projet de révision ou d’une transaction.
4. Inventorier les contrats persistés : blobs existants, JSON de profil, messages Service Bus, dead-letter, URLs éventuelles, données de test et scripts d’administration.
5. Relever chaque claim d’identité consommé aujourd’hui et la configuration effective de `UserIdentityIdClaim=preferred_username`.

Livrable : tableau des appels, des formats de clé actuels et du format cible, avec propriétaire de chaque modification.

## Phase 2 — Contrat d’identité partagé

1. Créer dans `JbtiEvolution.OraklLearn.Security` ou `JbtiEvolution.OraklLearn.Types` un type unique, par exemple `UserIdentity`, contenant `TenantId`, `ObjectId`, `UserName` et la clé canonique de profil.
2. Créer un seul résolveur de claims, utilisé par l’API et l’AdminAPI, qui :
   - exige `tid` et `oid`;
   - accepte le nom utilisateur uniquement comme libellé affichable;
   - valide et borne la valeur du nom utilisateur destinée à la métadonnée Blob;
   - encode les GUID au format `N`, en minuscules;
   - échoue explicitement avec `401`/`403` si les claims immuables attendus sont absents ou invalides.
3. Ajouter un constructeur de chemins centralisé : `GetProfileBlobId` et, si nécessaire, `GetLegacyProfileBlobId`.
4. Interdire les concaténations locales de chemins de profils au moyen d’une revue ciblée et d’un analyseur/test de recherche.
5. Mettre à jour la configuration pour que `tid` et `oid` soient disponibles dans les principals; ne plus considérer `preferred_username` comme identifiant de sécurité.

## Phase 3 — Lecture et création au format canonique

1. Calculer directement la clé canonique à partir de `tid` + `oid` et ne lire que ce blob.
2. Créer automatiquement un profil lorsqu’il est absent, avec `TenantId`, `ObjectId`, le nom utilisateur courant, un compte activé et **0 crédit**. Écrire aussi la métadonnée Blob `username`.
3. Créer les nouveaux profils uniquement à la clé déterministe `tid` + `oid`. L’écriture du blob doit être répétable sans écraser un profil existant.
4. Retourner une erreur explicite lorsque seul un blob historique existe : aucun fallback ni choix automatique n’est autorisé.

## Phase 4 — Adaptation de tous les producteurs et consommateurs

1. API : remplacer les extractions de `User.Identity.Name` et les appels directs à `CanReadUserProfile`/`CanWriteUserProfile` par le contrat d’identité partagé. Vérifier tous les contrôleurs : profil, collection, génération de livres/examens, éditeurs, KPI, indexeur, révision et prompts.
2. Generator.Host : faire transiter l’identité immuable dans les messages plutôt que de reconstruire une clé depuis `Username`. Rejeter les messages historiques dépourvus de l’identité complète, sauf pendant la fenêtre de compatibilité explicitement définie.
3. Indexer : modifier `ProfileStorageService` et chaque consommateur afin d’utiliser directement le storage id canonique dérivé de `tid` + `oid`. Vérifier la logique de retry, dead-letter et reprise.
4. RevisionProject.Core : remplacer les clés construites depuis `_projectProfile.UserId` et `_userProfile.UserId`; vérifier les profils de projet qui emploient encore le nom utilisateur comme segment de chemin.
5. AdminAPI : ne plus transformer arbitrairement `userId` avec `Replace("@", "")`. Les routes d’administration doivent cibler l’identifiant canonique, idéalement `tenantId` + `objectId`, et afficher le nom utilisateur sans l’utiliser comme clé.
6. Modèles, sérialisation et front-end : versionner les DTO/messages si l’identité est ajoutée; ne pas exposer le storage id interne lorsqu’un identifiant métier suffit.

## Phase 5 — Sécurité et contrôles de cohérence

1. Vérifier à chaque lecture que `TenantId` et `ObjectId` du profil correspondent aux claims authentifiés. Un décalage est un incident de sécurité, pas un profil de remplacement.
2. Protéger le chemin canonique contre les collisions et les écritures concurrentes; n’autoriser que les chemins calculés sous le préfixe `user/`.
3. Ne jamais faire confiance à `tid`, `oid`, `username` ou `storageId` fournis par le navigateur ou un message non authentifié; seuls les claims validés et les messages internes authentifiés peuvent alimenter ces champs.
4. Vérifier que les noms Blob ne contiennent que les GUID normalisés, sans séparateurs, segments relatifs, caractères de contrôle ou suffixes inattendus.
5. Écrire le nom utilisateur dans la métadonnée Blob `username` pour investigation, avec l’ETag du blob, sans le propager dans les traces et dead-letters.
6. Documenter que les métadonnées Blob sont des données personnelles : elles doivent être accessibles uniquement aux rôles de support autorisés et suivre la même politique de rétention que le profil.

## Phase 6 — Tests requis

1. Unitaires du résolveur : claims absents, GUID invalides, tenant différent, caractères Unicode, homographes, noms très longs et renommage du nom utilisateur.
2. Unitaires du constructeur de chemin : stabilité de `tid` + `oid`, sûreté Blob, absence de collision entre `a.b@x` et `ab@x`, et invariant « même identité = même chemin ».
3. Intégration stockage : création concurrente, profil déjà présent, profil absent, ETag, création et mise à jour conditionnelle de la métadonnée `username`, et rejet du format historique.
4. Intégration API : un utilisateur ne peut lire/écrire que le profil associé à ses propres `tid` + `oid`; les routes Admin suivent le même format canonique.
5. Intégration asynchrone : messages API → Generator → Indexer conservent la même identité et modifient le bon profil après redémarrage/retry.
6. Régression : profils, crédits, collections, livres, examens, révisions, traces et suppressions fonctionnent pour un profil migré et un nouveau profil.
7. Tests de déploiement : exécuter le dry-run sur une copie représentative des blobs; valider le nombre de migrations, les conflits et l’absence d’écrasement avant production.

## Phase 7 — Déploiement du breaking change

1. Déployer le code qui ne lit et n’écrit que le nouveau format.
2. Créer les quelques profils nécessaires avec leurs `tenantId` et `objectId` Entra avant de diriger les utilisateurs vers cette version.
3. Surveiller les erreurs `404`, les conflits d’identité et les messages rejetés : elles signalent un profil absent ou une intégration non mise à jour.
4. Archiver ou supprimer les blobs historiques dans une opération distincte, après validation métier.

## Critères de clôture

- Toute adresse de profil est résolue à partir de `tid` + `oid`, jamais du seul nom utilisateur.
- Le blob canonique est adressé uniquement par `tid` + `oid`; le dernier nom utilisateur connu est conservé dans sa métadonnée `username` à des fins d’investigation.
- Une même identité Entra ne peut pas créer deux profils, même sous concurrence ou après renommage.
- Deux noms utilisateurs dont la normalisation historique collisionne ne peuvent plus partager, lire ou écraser le même profil.
- Les flux API, AdminAPI, Generator, Indexer et révision utilisent le même contrat d’identité.
- Les migrations ambiguës sont isolées et traitées explicitement, sans choix automatique destructeur.
