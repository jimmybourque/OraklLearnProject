# Rapport d’analyse des risques du code C#

## Périmètre et méthode

Analyse statique de la solution `JbtiEvolution.OraklLearn.sln`, avec priorité aux surfaces exposées `JbtiEvolution.OraklLearn.API`, `JbtiEvolution.OraklLearn.AdminAPI` et `JbtiEvolution.OraklLearn.Catalog`, puis aux flux événementiels de `JbtiEvolution.OraklLearn.Generator.Host` et `JbtiEvolution.OraklLearn.Indexer`.

Les scénarios d’attaque ont été simulés en suivant les entrées contrôlables, les contrôles d’authentification et d’autorisation, les appels réseau, le stockage, les SAS Azure et les messages Service Bus. Aucun test offensif n’a été envoyé vers une infrastructure réelle. Les scores sont une cotation interne de 0 à 10 inspirée de CVSS, basée sur l’exploitabilité et l’impact visibles dans le code; ils ne constituent pas un calcul CVSS officiel.

Niveaux utilisés : **critique** de 9,0 à 10,0, **élevé** de 7,0 à 8,9, **moyen** de 4,0 à 6,9 et **faible** sous 4,0.

Pour chaque risque, les mentions suivantes sont utilisées :

- **Démontrée statiquement** signifie qu’un chemin déterministe est visible dans le code ou la configuration. Cela ne prouve pas qu’il a déjà été exploité en production.
- **Conditionnelle** signifie que l’exploitation dépend d’un élément non vérifié dans le dépôt, par exemple la joignabilité réseau, les claims Entra, un droit Azure ou le comportement du navigateur.
- **Exploitation réalisée : non** signifie qu’aucune requête malveillante, aucun message forgé, aucun appel OpenAI adversarial et aucune extraction de secret n’ont été exécutés. La méthode décrite est une simulation défensive par lecture du code, calcul local non sensible ou inspection de configuration.

## Résumé exécutif de mise à jour

- **Niveau global actualisé : critique.** Les risques déjà identifiés restent valides et six nouveaux risques de priorité P0 à P2 concernent les secrets Docker, l’identité des profils, l’isolation, les données OpenAI, le cycle de vie des données et la CI/CD.
- **Nouveaux risques les plus urgents :** CSHARP-055 (secrets dans le contexte de build), CSHARP-056 (collision d’identité vers les blobs) et CSHARP-059 (PII/contenu transmis à OpenAI sans politique de minimisation).
- **Actions immédiates :** exclure les secrets et `.git` du contexte Docker, révoquer/faire tourner les secrets ayant pu entrer dans un build et remplacer la clé de profil par le claim Entra `oid`.

## Synthèse des risques déjà documentés

| État | Risques | Conclusion de la nouvelle passe |
|---|---|---|
| Confirmés | CSHARP-045 à CSHARP-046 | Les preuves initiales restent présentes dans le code. |
| Corrigés | Aucun | Les anomalies corrigées ne sont pas conservées dans la liste active. |
| Obsolètes/supprimés | CSHARP-050, CSHARP-053, CSHARP-058, CSHARP-064 | Les risques ont été retirés du périmètre de cette analyse. |

## Threat model actualisé

### Acteurs et actifs critiques

- **Acteurs :** utilisateur authentifié malveillant, utilisateur Entra non administrateur, site web hostile, producteur Service Bus compromis, attaquant ayant accès au daemon/cache Docker, dépendance ou image compromise, opérateur interne trop privilégié et contenu indirectement hostile fourni au LLM.
- **Actifs :** profils et crédits, livres/examens privés ou publiés, prompts et réponses, clés OpenAI/Azure, chaînes Service Bus, clés de comptes Blob, cookies/tokens OIDC, registres d’indexation et disponibilité/coût des workers.
- **Frontières de confiance :** navigateur → API/AdminAPI; API → Catalog; API → Blob/Service Bus; Service Bus → Generator/Indexer; Generator → OpenAI/Azure Search; source Git → daemon Docker → registre; conteneurs → réseau et métadonnées cloud.

### STRIDE

| Menace | Scénario principal | Risques associés |
|---|---|---|
| Spoofing | message forgé, collision de clé de profil | CSHARP-045, 056 |
| Tampering | rejeu de transaction | CSHARP-046 |
| Repudiation | journaux injectables ou sans corrélation durable | CSHARP-065 |
| Information disclosure | secrets de build, prompts/PII chez OpenAI | CSHARP-055, 059 |

## Tableau de score consolidé des risques ouverts

| ID | Statut | Domaine | Score | Niveau | Probabilité | Impact | Priorité |
|---|---|---|---:|---|---|---|---|
| CSHARP-045 | Confirmé | Event-driven | 8,6 | Élevé | Moyenne | Critique | P1 |
| CSHARP-046 | Confirmé | Event-driven | 8,2 | Élevé | Élevée | Élevé | P1 |
| CSHARP-055 | Nouveau | Secrets/conteneurs | 9,4 | Critique | Élevée | Critique | P0 |
| CSHARP-056 | Nouveau | Identité/stockage | 9,0 | Critique | Élevée | Critique | P0 |
| CSHARP-059 | Nouveau | OpenAI/confidentialité | 8,0 | Élevé | Élevée | Élevé | P1 |
| CSHARP-065 | Nouveau | Détection/résilience | 6,0 | Moyen | Élevée | Moyen | P2 |

**Synthèse ouverte actualisée : 2 critiques, 3 élevées, 1 moyen (6 risques).**

## Anomalies de sécurité détectées

### CSHARP-045 — Messages événementiels non authentifiés cryptographiquement

- **CWE :** CWE-345, CWE-327.
- **Emplacements :** `JbtiEvolution.OraklLearn.API/Controllers/ControllerBase.cs:287-297` et `:431-438`; `JbtiEvolution.OraklLearn.Generator.Host/Processing/_framework/ProcessorFactory.cs:94-135`; `JbtiEvolution.OraklLearn.API/Controllers/IndexerController.cs:83-116` et `:165-198`; `JbtiEvolution.OraklLearn.Indexer/Services/QueueListenerService.cs:91-117`.
- **Constat :** le commentaire parle de « signature », mais la valeur est un SHA-256 non secret. Toute personne pouvant lire ou reconstruire la transaction peut recalculer ce hash. `HashAlg` n’est pas réellement utilisé lors de la validation. Les commandes d’indexation ne transportent même pas le hash calculé localement et le consumer vérifie uniquement le schéma et la version.
- **Scénario d’attaque simulé :** après compromission d’un droit Service Bus `Send`, d’une chaîne SAS ou d’un composant producteur, l’attaquant forge des commandes d’indexation, de relation de profil ou de génération. Le hash public ne prouve pas l’identité du producteur et ne bloque pas la modification coordonnée du message et de la transaction.
- **Exploitabilité démontrée :** **oui cryptographiquement**, car un SHA-256 sans secret peut être recalculé par toute personne connaissant le message. L’injection dans la file reste conditionnelle à un droit `Send` ou à la compromission d’un producteur.
- **Exploitation réalisée pendant l’audit :** **non**. **Méthode :** reconstruction sur papier de l’enveloppe et du calcul de hash à partir des champs publics, puis suivi du validateur consumer pour vérifier l’absence de clé, de MAC et de liaison d’audience. Aucun message n’a été fabriqué ou envoyé à Service Bus.
- **Impact :** publication ou retrait frauduleux de contenu, modification de relations de profils, consommation de ressources IA et corruption de l’état métier.
- **Correction possible :** utiliser des identités managées et des rôles Service Bus séparés `Send`/`Listen`, supprimer les chaînes partagées lorsque possible, puis authentifier l’enveloppe avec HMAC-SHA-256 ou une signature asymétrique dont la clé de vérification n’accorde aucun droit d’émission. Inclure schéma, version, transaction, horodatage, identifiant de message et audience dans la donnée signée; comparer en temps constant et rejeter les messages expirés.

### CSHARP-046 — Rejeu et double traitement des transactions

- **CWE :** CWE-294, CWE-362.
- **Emplacements :** `JbtiEvolution.OraklLearn.Core/MessageSender.cs:18-23`; `JbtiEvolution.OraklLearn.Generator.Host/Sheduler.cs:96-110` et `:114-138`; `JbtiEvolution.OraklLearn.Generator.Host/Processing/_framework/MessageProcessorBase.cs:121-168`.
- **Constat :** les messages initiaux n’ont pas de `MessageId` métier stable. Lorsqu’un mutex bloque le traitement, une copie est planifiée avec un nouvel identifiant aléatoire. Aucun registre durable « déjà traité » n’est consulté avant les appels coûteux. Service Bus fournit une livraison au moins une fois; un attaquant disposant de `Send` peut aussi rejouer un message valide.
- **Scénario d’attaque simulé :** le même corps est livré deux fois après perte d’un acquittement, redémarrage ou rejeu volontaire. Les deux exécutions passent par le quota, rappellent les services IA et réécrivent traces, livres ou événements.
- **Exploitabilité démontrée :** **oui comme défaut de résilience**, puisque le code recrée un identifiant lors du report et ne consulte pas d’inbox durable; l’exploitation volontaire reste conditionnelle à un droit d’émission ou de rejeu.
- **Exploitation réalisée pendant l’audit :** **non**. **Méthode :** simulation de séquence « effet externe réussi → acquittement perdu → seconde livraison » et comparaison des IDs et gardes parcourus dans `MessageSender`, `Sheduler` et `MessageProcessorBase`. Aucun doublon n’a été injecté dans une file.
- **Impact :** double coût, quota consommé plusieurs fois, états contradictoires et amplification de déni de service.
- **Correction possible :** utiliser un `MessageId` déterministe fondé sur le type et l’ID de transaction, préserver cet ID lors du report, activer la détection des doublons Service Bus et ajouter un inbox durable atomique côté consumer. La création de l’enregistrement « en traitement/terminé » doit être conditionnelle; tous les effets externes doivent être idempotents par ID de transaction.

### CSHARP-055 — Secrets inclus dans le contexte et le cache de build Docker

- **Statut :** nouveau — critique, score 9,4, priorité P0. **CWE :** CWE-798, CWE-200, CWE-522.
- **Emplacements :** `.dockerignore:1-31`; `.gitignore:400-407`; `JbtiEvolution.OraklLearn.API/Dockerfile:24-27`; `JbtiEvolution.OraklLearn.AdminAPI/Dockerfile:23-26`; `JbtiEvolution.OraklLearn.Catalog/Dockerfile:50-59`; `JbtiEvolution.OraklLearn.Generator.Host/Dockerfile:58-72`; `JbtiEvolution.OraklLearn.Indexer/Dockerfile:50-59`; `ConsoleApp1/Program.cs:13`.
- **Preuve :** Git ignore les fichiers `appsettings.secrets.json` et `*_secrets.env`, mais Docker ne suit pas `.gitignore`. `.dockerignore` ne les exclut pas, réinclut plusieurs éléments de `.git`, et chaque Dockerfile fait `COPY . .`. Supprimer `appsettings.secrets.json` seulement du dossier publié n’efface ni le contexte envoyé au daemon, ni la couche intermédiaire, ni un cache de build exporté. Une SAS Blob à permissions larges est aussi suivie dans `ConsoleApp1/Program.cs`; elle est expirée au moment de l’analyse, mais demeure dans l’historique Git.
- **Explication détaillée :** `.gitignore` agit uniquement sur Git; il ne contrôle ni les fichiers envoyés à `docker build`, ni les couches intermédiaires créées par le builder. Avec `COPY . .`, un secret local peut donc être transféré au daemon puis inclus dans une couche de l’étape `build`, même si une commande ultérieure le supprime du dossier `publish`. Les caches CI, exports de cache et journaux de build peuvent conserver cette couche. La fuite ne nécessite pas que le fichier apparaisse dans l’image finale : un opérateur du daemon, un job CI ou un registre de cache suffisamment privilégié peut inspecter les artefacts intermédiaires. Une clé récupérée permet ensuite d’agir directement sur Azure, Service Bus ou OpenAI selon ses permissions, sans passer par les contrôles HTTP de l’application.
- **Scénario d’attaque :** un utilisateur du daemon, du registre de cache ou d’un système CI extrait une couche intermédiaire et récupère les clés OpenAI/Azure et les chaînes Service Bus locales. Ces secrets permettent ensuite l’accès aux données ou la production de messages. Une ancienne SAS suivie confirme que le processus de prévention n’est pas étanche.
- **Exploitabilité démontrée :** **oui pour l’inclusion dans le contexte et la couche `COPY`**, car les règles observées ne filtrent pas ces fichiers. L’accès aux couches/cache exige toutefois un accès au daemon, à la CI ou au registre.
- **Exploitation réalisée pendant l’audit :** **non**. **Méthode :** comparaison mécanique de `.dockerignore` avec les chemins secrets, suivi de chaque `COPY . .` et recherche Git de motifs de credentials. La SAS suivie a seulement été identifiée comme expirée; aucun secret n’a été affiché dans le rapport, utilisé, extrait d’une image ou testé contre Azure.
- **Différence avec l’analyse précédente :** la section « secrets locaux ignorés par Git » était vraie mais incomplète; le chemin Docker constitue un canal de fuite distinct. Aucun doublon n’existait dans les anomalies ouvertes.
- **Correction :** exclure explicitement `**/appsettings.secrets.json`, `.containers-envs-secrets/`, `**/*_secrets.env`, `.git/` et les artefacts locaux dans `.dockerignore`; retirer les réinclusions `.git`; fournir les secrets uniquement à l’exécution via Key Vault/identité managée ou secrets orchestrateur; si un secret est requis au build, utiliser un secret BuildKit non persisté. Retirer la SAS du code, révoquer ou régénérer tout secret encore valide et purger l’historique selon la procédure de l’organisation.
- **Validation :** placer des canaris non secrets dans les chemins exclus, construire avec cache exportable, puis vérifier qu’ils sont absents du contexte, de toutes les couches et de l’image finale; exécuter un scanner de secrets sur le dépôt et son historique. **Risque résiduel :** les copies déjà envoyées à un daemon, une CI ou une sauvegarde nécessitent rotation et investigation; modifier seulement `.dockerignore` ne les révoque pas.

### CSHARP-056 — Collision et divergence de la clé d’identité des profils

- **Statut :** nouveau — critique, score 9,0, priorité P0. **CWE :** CWE-639, CWE-178, CWE-706.
- **Emplacements :** `JbtiEvolution.OraklLearn.Core/HttpHelpers.cs:5-8`; `JbtiEvolution.OraklLearn.API/Controllers/ControllerBase.cs:56-64`, `:87-97`, `:135-144`, `:406`; `JbtiEvolution.OraklLearn.Indexer/Services/ProfileStorageService.cs:14-18`; `JbtiEvolution.OraklLearn.Generator.Host/Processing/_framework/MessageProcessorBase.cs:172-188`; `JbtiEvolution.OraklLearn.AdminAPI/Controllers/UserProfilesController.cs:245-267`; configuration effective `UserIdentityIdClaim=preferred_username`.
- **Preuve :** l’API, l’Indexer et le Generator suppriment tous les caractères non alphanumériques du nom utilisateur pour former la clé Blob. Cette transformation n’est pas injective : plusieurs UPN distincts deviennent le même identifiant. AdminAPI applique une autre règle qui retire uniquement `@`; les mêmes profils ne sont donc pas adressés uniformément. `preferred_username` est une donnée d’affichage susceptible de changer, et non l’identifiant immuable de l’objet Entra.
- **Explication détaillée :** une clé de stockage doit être une fonction injective de l’identité et rester stable pendant toute sa durée de vie. La suppression de caractères viole la première propriété : `a.b@example.com` et `ab@example.com` produisent la même clé dans plusieurs composants. La deuxième propriété est aussi violée, car un changement de `preferred_username` peut faire apparaître un nouvel utilisateur de stockage tout en laissant les données sous l’ancien nom. Enfin, les règles différentes entre AdminAPI et les workers créent deux vues du même compte. Le résultat peut être une collision de données, une consommation de crédits sur le mauvais profil, une modification administrative qui ne touche pas le profil utilisé par l’API, ou une indisponibilité par écrasement concurrent.
- **Scénario d’attaque :** deux identités dont les noms ne diffèrent que par ponctuation entrent en collision. Selon l’ordre de création et les modes d’écrasement, une identité peut lire ou consommer le profil, les crédits ou les relations de l’autre; AdminAPI peut modifier un autre blob que celui utilisé par l’API.
- **Exploitabilité démontrée :** **oui de façon déterministe pour la collision**. Par exemple, `a.b@example.com` et `ab@example.com` deviennent tous deux `abexamplecom` avec `RemoveNonAlphanumeric`; AdminAPI produit deux clés différentes, ce qui démontre aussi la divergence interservices. L’existence de tels comptes en production n’a pas été vérifiée.
- **Exploitation réalisée pendant l’audit :** **non sur des profils réels**. **Méthode :** application locale de la fonction pure à des identifiants synthétiques, puis comparaison avec `UserIdToStorageId` d’AdminAPI et traçage de la clé dans API, Generator et Indexer. Aucun compte Entra ni blob n’a été créé, lu ou écrasé.
- **Différence avec l’analyse précédente :** ce problème transversal d’identité n’était pas documenté; il concerne la normalisation des identités et reste distinct des contrôles de relations de profil.
- **Correction :** construire la clé canonique à partir des claims immuables `tid` et `oid`, par exemple `profiles/{base64url(tid)}_{base64url(oid)}.json` ou leur SHA-256; centraliser cette fonction dans Core; conserver UPN/courriel seulement comme attribut modifiable. Préparer une migration atomique avec inventaire des collisions, table ancien→nouveau, période de double lecture contrôlée et journal d’audit; ne jamais résoudre silencieusement deux anciens profils vers le même objet.
- **Validation :** tests unitaires de propriété démontrant qu’un ensemble de `tid/oid` distincts produit des clés distinctes; tests d’intégration API/Admin/Generator/Indexer avec la même identité; cas de collision de ponctuation, changement d’UPN et deux tenants. **Risque résiduel :** les collisions historiques doivent être arbitrées manuellement avant migration.

### CSHARP-059 — Données utilisateur envoyées à OpenAI sans gouvernance de confidentialité

- **Statut :** nouveau — élevé, score 8,0, priorité P1. **CWE :** CWE-359, CWE-200, CWE-212.
- **Emplacements :** `JbtiEvolution.OraklLearn.Generator/PromptBuilder.cs:522-527`, `:530-556`, `:559-590`, `:593-635`; `JbtiEvolution.OraklLearn.OpenAI/OpenAIClient.cs:92-171`, `:225-255`; absence de classification/rétention dans la configuration suivie.
- **Preuve :** des chapitres complets, sujets, titres, contraintes, audio et transcriptions peuvent être transmis au fournisseur. Aucun contrôle central ne classe ou expurge PII, secret, donnée de mineur ou contenu confidentiel; aucun consentement/avis, politique par tenant, localisation, durée de conservation interne ou identifiant pseudonyme de sécurité n’est visible. La modération existante est un contrôle de sûreté du contenu, pas une minimisation de données.
- **Scénario d’attaque :** un utilisateur colle des données personnelles, une clé ou un document confidentiel dans un chapitre; elles sont envoyées au modèle puis conservées dans les transactions, traces ou systèmes du fournisseur selon la configuration contractuelle. Une extraction ultérieure via logs, support ou compromission augmente l’impact.
- **Exploitabilité démontrée :** **oui pour le transfert de contenu non minimisé**, car les méthodes de prompt et audio transmettent directement les données; la conservation exacte chez le fournisseur est conditionnelle au contrat, au projet et aux contrôles OpenAI réellement configurés.
- **Exploitation réalisée pendant l’audit :** **non**. **Méthode :** traçage de chapitres/audio synthétiques depuis `PromptBuilder` jusqu’aux clients OpenAI et recherche de DLP, pseudonymisation, consentement et rétention. Aucun contenu personnel ni secret n’a été envoyé à OpenAI.
- **Correction :** établir un inventaire des données et une base légale; bloquer les catégories interdites, détecter et pseudonymiser PII/secrets avant appel, minimiser les extraits, chiffrer en transit/au repos, définir rétention et suppression. Pour les comptes admissibles, évaluer Zero Data Retention ou Modified Abuse Monitoring avec OpenAI; configurer un identifiant de sécurité pseudonyme, des projets/clés séparés et une restriction d’egress. Informer clairement l’utilisateur et obtenir le consentement requis.
- **Validation :** corpus DLP avec courriel, téléphone, identifiant gouvernemental, secret synthétique et données de mineur; vérifier blocage/expurgation avant réseau, absence dans logs et suppression de bout en bout. **Risque résiduel :** la détection DLP est probabiliste; les contrats, régions et endpoints réellement utilisés doivent être validés avec juridique et le fournisseur.

### CSHARP-065 — Observabilité de sécurité, santé et détection insuffisantes

- **Statut :** nouveau — moyen, score 6,0, priorité P2. **CWE :** CWE-778, CWE-223.
- **Emplacements :** absence de `AddHealthChecks`, `MapHealthChecks` et OpenTelemetry dans API, AdminAPI, Catalog, Generator.Host et Indexer; `docker-compose.yml:1-108` sans `healthcheck`.
- **Preuve :** aucun signal de santé applicatif suivi, corrélation distribuée, métrique de sécurité ou alerte n’est visible pour les échecs d’autorisation, `429`, âge de queue, dead letters, rejeux, coûts/tokens OpenAI, erreurs DLP ou opérations Admin. Les paquets éventuellement référencés ne constituent pas une instrumentation active.
- **Scénario :** une campagne de brute force, un abus de génération, une queue bloquée ou une exfiltration lente reste indétectée jusqu’à l’impact financier ou utilisateur.
- **Exploitabilité démontrée :** **non comme attaque autonome; déficit de détection confirmé**. L’absence d’instrumentation visible augmente le temps de détection mais ne crée pas à elle seule un accès.
- **Exploitation réalisée pendant l’audit :** **non**. **Méthode :** recherche des healthchecks, OpenTelemetry, métriques, corrélation et alertes, puis mapping des signaux requis aux scénarios 401/403/429/DLQ/coût. Aucun bruit d’attaque ni incident synthétique n’a été généré.
- **Correction :** propager un identifiant de corrélation de l’API au message et aux appels externes; ajouter traces/métriques OpenTelemetry sans contenu utilisateur; healthchecks séparant liveness/readiness; tableaux de bord et alertes sur 401/403/429, changements Admin, queue/DLQ, rejeux, latence et coût IA par tenant; journal d’audit immuable des actions sensibles avec rétention définie.
- **Validation :** exercices contrôlés d’échec OpenAI/Blob/Service Bus, rafale `429`, message rejoué, action Admin et accumulation DLQ; vérifier détection, corrélation, absence de PII et délai d’alerte. **Risque résiduel :** la télémétrie elle-même est sensible; appliquer minimisation, ACL et rétention.

## Scénarios de flux événementiels et risques de cohérence

Le flux nominal est `Controller.Post` → persistance de transaction → `MessageSender.Send` → `Sheduler.MessageHandler` → `ProcessorFactory` → processeur spécialisé → stockage des résultats → acquittement Service Bus. La sécurité de ce flux dépend donc simultanément des droits sur le blob de transaction, des droits Service Bus, de l’authenticité du message et de l’idempotence du consumer.

Le flux d’indexation effectue une écriture d’index puis envoie un message secondaire de relation de profil. Dans `IndexingCommandProcessor.cs:55-74`, `:78-94`, `:114-130` et `:134-150`, le message secondaire peut être envoyé même si `WriteIndex` retourne `false`. Une panne entre les deux effets peut donc créer un catalogue et un registre incohérents. La correction durable est un outbox transactionnel ou, à défaut, une machine d’état persistée avec reprise idempotente.

## Gestion des secrets et dépendances

- Les fichiers locaux `appsettings.secrets.json` et `*_secrets.env` sont ignorés par Git, mais pas par le contexte Docker : voir CSHARP-055. Leurs valeurs ne sont volontairement pas reproduites. Un emplacement source suivi contient en outre une SAS Blob expirée; elle doit être retirée et l’historique scanné. Le fait qu’elle soit expirée réduit l’urgence de révocation de cette valeur précise, sans corriger le processus.
- Plusieurs composants utilisent des clés de compte de stockage et des chaînes Service Bus à large impact. Préférer identités managées, RBAC `Send`/`Listen` séparés, Key Vault et rotation automatisée; éviter toute clé de compte lorsque l’API Azure supporte Entra ID.
- La commande locale `dotnet list package --vulnerable --include-transitive --no-restore` n’a pas pu accéder à la configuration NuGet utilisateur dans le bac à sable. Aucune conclusion « sans CVE » ne peut donc être tirée. Exécuter NuGet Audit dans une CI autorisée, avec dépendances transitives, lock files et blocage des vulnérabilités élevées/critiques non dérogées.

## Guide de hardening recommandé

### ASP.NET Core et OAuth/OIDC

- Définir des politiques explicites par fonction (`AdminOnly`, `Catalog.Read`, propriétaire de ressource) et appliquer le refus par défaut. Distinguer tokens délégués (`scp`) et applicatifs (`roles`); valider issuer, audience, tenant et durée.
- Utiliser `tid` + `oid` pour l’identité interne, jamais un courriel/UPN normalisé. Centraliser la résolution et tester tous les services.
- Activer `AddRateLimiter` avec partition par identité et IP, limites de concurrence pour les appels coûteux, taille maximale Kestrel/formulaire/JSON et budget de tokens/coût réservé avant mise en queue.
- Ajouter antiforgery et validation d’`Origin` aux mutations avec cookie; limiter CORS aux origines/méthodes/en-têtes requis; ne jamais combiner origine dynamique et credentials.
- Forcer TLS au seul ingress, fermer les ports internes, configurer les proxies connus, HSTS, CSP à nonces, `frame-ancestors`, `nosniff`, `Referrer-Policy` et `Permissions-Policy`.
- Persister/protéger Data Protection et le cache de tokens en environnement répliqué. Retourner des `ProblemDetails` sans stack trace, identifiant interne ou détail de dépendance.

Exemple de politique, à adapter aux claims Entra réellement émis :

```csharp
services.AddAuthorization(options =>
{
    options.AddPolicy("AdminOnly", policy =>
        policy.RequireAuthenticatedUser()
              .RequireClaim("roles", "OraklLearn.Admin"));
});
```

### Workers et architecture événementielle

- Une identité managée par producteur/consumer, avec `Send` ou `Listen` seulement sur la file requise; aucune chaîne SAS partagée entre API, Generator et Indexer.
- Enveloppe versionnée contenant `messageId`, `transactionId`, `subjectId`, `issuedAt`, `expiresAt`, `audience`, `schema` et `schemaVersion`; taille et valeurs bornées avant désérialisation métier.
- HMAC/signature de l’enveloppe si la frontière de confiance l’exige, mais surtout RBAC et séparation des identités. Rejet des messages expirés, mauvaise audience ou version inconnue.
- Inbox durable avec insertion conditionnelle avant effets, `MessageId` stable lors des reports, détection de doublons Service Bus, handlers idempotents et outbox pour les effets multiples.
- Concurrence et préfetch bornés, backpressure, nombre maximal de livraisons, DLQ sans donnée sensible et procédure automatisée de réconciliation/rejeu autorisé.

### OpenAI et sécurité LLM

- Classer/minimiser les données avant appel; détecter secrets/PII et pseudonymiser. Ne jamais placer une clé, un token, une instruction d’administration ou des données d’un autre tenant dans le prompt.
- La documentation OpenAI indique que les données API ne servent pas à l’entraînement par défaut, mais que les journaux de surveillance des abus peuvent contenir prompts/réponses et être conservés jusqu’à 30 jours; valider contractuellement la région et l’éligibilité à Zero Data Retention/Modified Abuse Monitoring.
- Appliquer `MaxTokens`, timeout et `CancellationToken` dans les options de l’appel SDK; limiter taille du prompt, parallélisme, retries et coût par utilisateur/tenant. Utiliser un client injecté et réutilisable.
- Considérer chaque contenu récupéré et chaque réponse comme non fiable : délimitation des données, schéma de sortie strict, validation métier, modération adaptée et désinfection HTML/Markdown. Aucun prompt système ne remplace ces contrôles.
- Tenir un registre de modèles/snapshots et un jeu d’evals : injection directe/indirecte, fuite, sûreté, qualité, coût et latence. Déploiement canari et rollback avant migration de modèle.
- Aucun tool/function calling n’est présent aujourd’hui. S’il est ajouté, liste blanche d’outils, autorisation serveur par utilisateur, arguments typés, egress restreint et confirmation humaine pour toute action irréversible.

### Conteneurs, réseau et cloud

- `.dockerignore` en liste blanche autant que possible; aucun secret ni `.git` dans le contexte. Secrets seulement à l’exécution ou montage BuildKit éphémère.
- Images officielles minimales, versions et digests épinglés, compte de service explicite, ACL minimales, répertoire temporaire dédié, système en lecture seule lorsque possible.
- Séparer l’ingress, les API internes et les workers; aucune publication directe de Catalog/AdminAPI; filtrer l’egress vers OpenAI/Azure et bloquer loopback, réseaux privés et métadonnée pour les téléchargements externes.
- Limites CPU/mémoire/concurrence, healthchecks, redémarrage borné et arrêt gracieux avec `CancellationToken`. Utiliser secrets orchestrateur/Key Vault, private endpoints et pare-feu Azure lorsque le modèle de coût le permet.
- Produire SBOM, scan CVE, signature et attestation de provenance; déployer par digest et faire vérifier la signature par la plateforme.

Extrait Compose indicatif; les propriétés exactes dépendent de l’orchestrateur et de Windows containers :

```yaml
services:
  catalog:
    expose: ["8080"]       # pas de port hôte
    networks: [application]
    healthcheck:
      test: ["CMD", "curl", "--fail", "http://localhost:8080/health/live"]
    deploy:
      resources:
        limits: { cpus: "1.0", memory: 1G }
```

### CI/CD, observabilité et données

- Pipeline obligatoire : restore verrouillé, compilation/tests, NuGet Audit transitif, SAST, scan de secrets et historique, scan IaC/image, SBOM, signature, provenance et déploiement par artefact immuable.
- Corréler requête→transaction→message→appel OpenAI sans journaliser le contenu; mesurer 401/403/429, changements Admin, taux de rejet/modération, DLQ, âge des files, retries, tokens, coût, latence et erreurs par tenant pseudonymisé.
- Journal d’audit append-only pour crédits, rôles, suppressions, publications et replays; horloge fiable, ACL dédiées, rétention et alertes d’altération.
- Matrice de conservation couvrant profil, livre, audio/image, prompt/réponse, transaction, trace, cache, index, DLQ et sauvegarde; suppression orchestrée, reprise idempotente et preuve de fin.

## Plan d’action priorisé

| Horizon | Actions | Critère de sortie |
|---|---|---|
| 0–48 h | Corriger `.dockerignore`; retirer/scanner les secrets et faire tourner toute valeur potentiellement exposée; fermer les ports HTTP directs; imposer `AdminOnly`; désinfecter les sorties HTML; geler la création de nouvelles clés de profil avec l’algorithme actuel. | Aucun secret dans contexte/couches; tests `403` et XSS passants; seuls les endpoints TLS de l’ingress sont joignables. |
| 2 semaines | Concevoir/migrer `tid+oid`; appliquer rate limits, tailles, tokens, timeout/cancellation; scopes Catalog; CORS/CSRF/headers; identités Service Bus minimales; MessageId stable/inbox; réseau et compte conteneur minimaux; politique PII/OpenAI. | Tests interservices d’identité, charge/429, rejeu et confidentialité automatisés; métriques de coût et DLQ disponibles. |
| 1–2 mois | Outbox/réconciliation; suppression et rétention complètes; stockage partagé multi-nœuds pour Data Protection/cache; CI supply-chain, SBOM/signature; egress/private endpoints; evals modèles et télémétrie distribuée. | Déploiement refusé si non signé/vulnérable; exercice de suppression, reprise et rollback réussi. |
| Continu | Revue trimestrielle STRIDE/ASVS/API Top 10, rotation et inventaire des secrets, patching images/dépendances, pentest autorisé, tests de restauration et exercices d’incident. | Risques acceptés avec propriétaire, échéance, preuve et date d’expiration. |

Ordre P0 recommandé : CSHARP-055 → CSHARP-056. Cet ordre réduit d’abord la possibilité de compromission des clés et du stockage.

## Checklist de revue avant mise en production

- [ ] Aucun secret/SAS/connexion dans Git, historique, contexte Docker, couche, log, DLQ ou SBOM.
- [ ] AdminAPI exige un app-role; Catalog exige scope/rôle; chaque accès objet vérifie propriétaire et tenant.
- [ ] Clé de profil fondée sur `tid+oid`, identique dans API, AdminAPI, Generator et Indexer; collisions historiques traitées.
- [ ] Toutes les entrées ont longueur, format, type et taille bornés; rate limit et limite de concurrence testés.
- [ ] Téléchargements externes sans accès aux IP privées, loopback, métadonnées et services Compose; redirections et taille contrôlées.
- [ ] HTML/Markdown généré ou importé désinfecté; CSP active; corpus XSS réussi.
- [ ] Messages authentifiés/autorisés, versionnés, expirables, idempotents; rejeu et panne entre effets testés.
- [ ] Prompts minimisés et passés au DLP; sorties validées; modération et evals couvrent tous les flux requis.
- [ ] Modèles/endpoints approuvés, non dépréciés, avec budget, timeout, cancellation et rollback.
- [ ] TLS uniquement, proxies connus, CORS restreint, CSRF explicite, en-têtes de sécurité vérifiés.
- [ ] Conteneurs sans privilège inutile, réseaux/egress séparés, limites et healthchecks; images par digest et signature.
- [ ] NuGet, OS, IaC, SAST et secrets scannés en CI; exceptions avec propriétaire et expiration.
- [ ] Logs structurés sans PII/secret; corrélation et alertes 401/403/429/DLQ/coût actives.
- [ ] Suppression, rétention, sauvegarde et restauration testées de bout en bout.
- [ ] Chaque risque ouvert a propriétaire, échéance, test d’acceptation et décision de risque résiduel.

## Références normatives et fournisseur

- OWASP Top 10, OWASP API Security Top 10, OWASP ASVS et OWASP LLM Top 10 pour les catégories d’attaque et les exigences de validation.
- Microsoft ASP.NET Core Security, Microsoft Entra ID, Azure Service Bus, Azure Container et Azure Well-Architected Framework pour l’implémentation des contrôles.
- [OpenAI — Data controls in the API platform](https://platform.openai.com/docs/models/default-usage-policies-by-endpoint) pour entraînement, journaux d’abus, Zero Data Retention et Modified Abuse Monitoring.
- [OpenAI — Model catalog](https://developers.openai.com/api/docs/models/all) et [OpenAI — omni-moderation-latest](https://developers.openai.com/api/docs/models/omni-moderation-latest) pour le cycle de vie et le modèle de modération.

## Journal de mise à jour de cette analyse

- **Traçabilité d’exploitation ajoutée :** chaque risque indique désormais si l’exploitabilité est démontrée ou conditionnelle, si une exploitation a réellement été exécutée et la méthode de simulation défensive utilisée. Aucune exploitation active n’a été réalisée pendant cette analyse.
- **Explications critiques ajoutées :** les risques classés critiques détaillent maintenant le flux technique, la frontière de confiance, le scénario d’impact et la raison de leur criticité.
- **Ajoutés :** CSHARP-055 à CSHARP-059, puis CSHARP-065.
- **Retiré :** anomalie de suppression trop large des relations, après vérification de l’ajout du filtre `ProfileId` dans `ProfileRelationshipCommandProcessor`.
- **Confirmés inchangés :** CSHARP-045 à 046.
- **Corrigés confirmés :** aucune anomalie corrigée n’est conservée dans le document.
- **Supprimés ou fusionnés :** le risque de confiance globale envers les en-têtes proxy a été retiré à la demande; les autres constats conservent des causes et corrections distinctes.
- **Correction de conclusion antérieure :** les secrets locaux sont ignorés par Git, mais sont inclus dans le contexte Docker; une SAS expirée est suivie dans un projet utilitaire.
- **Hypothèses :** les ports Compose peuvent être atteignables hors ingress tant qu’un pare-feu externe n’est pas démontré; les fichiers secrets locaux représentent les valeurs injectées au déploiement; aucun contrôle non suivi (WAF, policy Azure, CI externe) n’a été crédité sans preuve.
- **Vérifications manquantes :** configuration réelle Entra (rôles/assignations), ACL/RBAC Azure, réseau/ingress/WAF, paramètres Service Bus, registre/cache Docker, contrats et région OpenAI, scans NuGet/image/IaC, rétention des sauvegardes et tests dynamiques sur un environnement autorisé.

## Éléments positifs observés

- Les contrôleurs fonctionnels de l’API principale utilisent `[Authorize]` et vérifient généralement l’identité du profil ainsi que l’appartenance du livre ou de l’examen avant lecture ou mutation.
- Les SAS de lecture et d’écriture sont limitées dans le temps et à un blob; la SAS d’upload n’accorde que `Write`.
- L’Indexer valide le schéma et la version des messages, dead-letter les erreurs et utilise des ETag pour plusieurs écritures concurrentes.
- Les fichiers de secrets locaux sont ignorés par Git et les configurations principales suivies utilisent des valeurs de remplacement; CSHARP-055 documente toutefois la faille distincte du contexte Docker et la SAS expirée suivie dans un utilitaire.
