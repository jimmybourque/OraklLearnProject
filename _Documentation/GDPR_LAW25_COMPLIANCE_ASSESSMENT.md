# Évaluation de la conformité au RGPD et à la Loi 25 du Québec

## Objet et limites de ce document

Ce document explique, en termes simples, ce que signifie généralement être conforme au Règlement général sur la protection des données de l’Union européenne (RGPD) et à la Loi sur la protection des renseignements personnels dans le secteur privé du Québec (communément appelée Loi 25) pour cette application.

Il est fondé sur une revue du code source et de la configuration des projets API, AdminAPI, générateur, stockage, authentification, traçage et intégration OpenAI de ce dépôt. Il s’agit d’une évaluation technique de ce qui est visible dans le code; ce document ne constitue pas un avis juridique, une certification, une analyse d’impact relative à la protection des renseignements personnels ni une confirmation de conformité d’un déploiement en production.

La conclusion juridique dépend également de faits qui ne se trouvent pas dans le code source : le rôle de l’organisation comme responsable du traitement, sous-traitant ou fournisseur de services; l’emplacement des utilisateurs et du traitement; les contrats; les avis; les finalités commerciales; les décisions de conservation; les conditions des fournisseurs; ainsi que les procédures opérationnelles.

## Conclusion générale

Le code contient plusieurs éléments utiles de protection de la vie privée et de sécurité, notamment le contrôle d’accès authentifié, les vérifications de rôles, les contrôles de propriété, la suppression de plusieurs catégories de données de compte, la protection des témoins d’authentification, l’expiration des entrées du cache MSAL, les en-têtes HTTPS et de sécurité, les vérifications d’origine liées à la protection contre la falsification de requêtes intersites (CSRF), la limitation de débit et des contrôles visant à réduire les risques de falsification de requêtes côté serveur lors du téléchargement d’images.

Ces contrôles ne constituent pas, à eux seuls, une conformité au RGPD ou à la Loi 25. Le dépôt ne démontre pas l’existence d’un programme complet de gestion de la vie privée. En particulier, la revue n’a pas trouvé de preuve d’un inventaire complet des données et d’un registre des traitements, d’une base juridique documentée pour chaque finalité, d’un avis de confidentialité complet, d’une politique officielle de conservation couvrant les traces, journaux, sauvegardes et caches, d’un processus d’accès et d’exportation des données, d’un processus de rectification pour la personne concernée, d’une procédure de réponse aux incidents, d’ententes de traitement des données avec les fournisseurs, ni d’une analyse d’impact relative à la vie privée pour le traitement par l’IA et les services infonuagiques.

La conclusion appropriée est donc la suivante : **des contrôles de protection de la vie privée sont partiellement implémentés, mais la conformité n’est pas démontrée par le code source**. Les éléments indiqués comme « non démontrés » doivent être validés et complétés par l’organisation ainsi que par ses spécialistes de la vie privée, du droit et de la sécurité.

## Que signifie être conforme au RGPD?

Le RGPD encadre le traitement des données à caractère personnel. Le « traitement » comprend notamment la collecte, la conservation, la lecture, la modification, l’envoi, l’indexation, l’analyse et la suppression d’informations. Les données à caractère personnel sont les informations qui identifient directement ou indirectement une personne; un identifiant utilisateur, des identifiants de locataire ou d’objet, un nom de compte, un nom de profil, un historique de transactions et du contenu associé à un utilisateur peuvent donc constituer des données à caractère personnel.

En pratique, une application doit pouvoir expliquer :

1. **Pourquoi** chaque catégorie de données est collectée et quelle base juridique soutient cette finalité.
2. **Quelles données** sont collectées, qui les reçoit, où elles sont traitées et combien de temps elles sont conservées.
3. **Comment** les personnes peuvent exercer leurs droits, notamment l’accès, la rectification, l’effacement, la limitation, l’opposition et la portabilité lorsque ces droits s’appliquent.
4. **Comment** l’organisation protège les informations et détecte, enquête sur et signale les incidents.
5. **Comment** l’organisation démontre que ces décisions et contrôles sont appliqués.

Les principes du RGPD comprennent la licéité, l’équité et la transparence; la limitation des finalités; la minimisation des données; l’exactitude; la limitation de la conservation; l’intégrité et la confidentialité; ainsi que la responsabilité. Voir le [texte officiel du RGPD sur EUR-Lex](https://eur-lex.europa.eu/legal-content/EN/ALL/?uri=celex:32016R0679), notamment les articles 5, 6, 12 à 22, 28, 30, 32 et 33 à 35.

## Que signifie être conforme à la Loi 25?

La Loi 25 a modifié la Loi sur la protection des renseignements personnels dans le secteur privé. Elle s’applique aux renseignements personnels détenus dans le cadre de l’exploitation d’une entreprise, y compris aux renseignements conservés par un tiers. Un renseignement personnel est une information concernant une personne physique qui permet de l’identifier directement ou indirectement.

En pratique, une organisation doit pouvoir démontrer qu’elle :

- attribue la responsabilité de la protection des renseignements personnels;
- recueille uniquement les renseignements nécessaires aux fins indiquées;
- explique aux personnes les fins et les principales conditions de traitement;
- obtient un consentement valide lorsqu’il est requis, particulièrement pour les renseignements sensibles;
- applique des mesures de sécurité raisonnables selon la sensibilité et le risque;
- conserve des renseignements exacts lorsqu’ils servent à prendre une décision concernant une personne;
- conserve les renseignements uniquement pendant la période nécessaire et dispose de règles de destruction ou d’anonymisation;
- traite les demandes d’accès, de rectification, de suppression et de communication des renseignements informatisés dans un format structuré;
- réalise une analyse d’impact relative à la vie privée pour les projets ou systèmes visés et évalue les transferts à l’extérieur du Québec lorsque requis;
- évalue les incidents de confidentialité, conserve les registres requis et avise la Commission et les personnes concernées lorsque le seuil légal est atteint.

Voir la [Loi québécoise officielle (P-39.1)](https://www.legisquebec.gouv.qc.ca/en/document/cs/P-39.1.pdf), notamment les articles 1 à 3, 3.1, 8.1, 10 à 12, 27 à 29 et 63.5 à 63.8, ainsi que le [Règlement officiel du Québec sur les incidents de confidentialité](https://www.legisquebec.gouv.qc.ca/en/document/cr/A-2.1%2C%20r.%203.1/).

## Données et traitements observés dans le code

| Données ou traitement | Éléments observés dans le dépôt | Signification pour la vie privée |
|:---|:---|:---|
| Informations d’identité | `JbtiEvolution.OraklLearn.Types\Transactions\TransactionBase.cs` contient `UserId`, `TenantId` et `ObjectId`. L’authentification utilise les revendications Microsoft Entra ID et des témoins d’application dans les projets API et AdminAPI. | Ces identifiants identifient ou peuvent distinguer un compte et doivent être inclus dans l’inventaire des données et le modèle de contrôle d’accès. |
| Profil utilisateur | `JbtiEvolution.OraklLearn.AdminAPI\Controllers\UserProfilesController.cs` lit, crée, modifie et supprime des profils contenant le prénom, le nom, l’identifiant utilisateur, les identifiants de locataire et d’objet, les événements, les collections, l’état d’activation et des informations financières ou de crédits. | Les noms, identifiants de compte, historiques et informations financières ou de crédits sont des renseignements personnels. L’organisation doit définir la finalité et la durée de conservation de chaque catégorie. |
| Livres, examens, données de l’éditeur et projets de révision | Le processus de suppression d’un profil supprime le contenu privé du catalogue, les caches de l’éditeur et les projets de révision associés à un profil. | Les textes, médias et travaux éducatifs créés par un utilisateur peuvent contenir des renseignements personnels ou sensibles même si le profil ne les contient pas directement. |
| Transactions et traces | `JbtiEvolution.OraklLearn.Generator.Host\Processing\_framework\MessageProcessorBase.cs` écrit des instantanés de transactions et des données de traçage dans le stockage de traçage. Le modèle de transaction contient les identifiants utilisateur, locataire et objet. L’AdminAPI expose `GET trace/{traceId}.json`. | Les traces sont des données personnelles lorsqu’elles peuvent être associées à un utilisateur. Elles peuvent aussi contenir des invites, du contenu généré, des erreurs ou des informations opérationnelles. Une politique distincte d’accès, de minimisation et de conservation est nécessaire. |
| Traitement par l’IA et l’inférence | `JbtiEvolution.OraklLearn.OpenAI\OpenAIClient.cs` appelle des opérations de conversation, audio, image, modération et correction orthographique ou d’inférence. Les contrôleurs créent des transactions à partir de sujets, thèmes et contenus fournis par les utilisateurs. | L’organisation doit documenter ce qui est transmis à chaque fournisseur, la finalité, la localisation géographique, le rôle du fournisseur, les garanties contractuelles, la conservation et les informations fournies aux utilisateurs. |
| Stockage et archives | Le stockage Azure Blob est utilisé pour les profils, les données du catalogue, les données de l’éditeur et des révisions ainsi que les traces de transactions. L’indexeur peut archiver le contenu supprimé et générer des rapports d’intégrité. | La suppression de l’enregistrement actif ne prouve pas automatiquement la suppression des archives, corbeilles, sauvegardes, journaux ou systèmes des fournisseurs. |
| Témoins d’authentification et cache de jetons | `JbtiEvolution.OraklLearn.Security\Caching\FileDistributedCache.cs` conserve sur disque des entrées de cache sérialisées, les fait expirer et supprime les entrées expirées lors de leur lecture. La configuration de sécurité conserve les clés de protection des données et un cache de jetons MSAL. | Les témoins, clés de protection des données et caches de jetons sont sensibles sur le plan de la sécurité. Leurs permissions de répertoire, leur modèle de partage, leurs sauvegardes et leurs règles de purge doivent être documentés. |
| Télémétrie et journaux | Les projets utilisent `ILogger`, des événements de console ou de traçage ainsi que la configuration Application Insights. Les traces de traitement contiennent des informations système et transactionnelles. | La conservation, l’accès, le caviardage et la localisation du fournisseur des journaux et de la télémétrie font partie de l’analyse de la vie privée; ils ne peuvent pas être ignorés parce qu’il s’agit de « journaux techniques ». |

## Contrôles soutenus par le code source

Les éléments suivants sont des constats positifs et ne constituent pas une déclaration de conformité juridique :

| Contrôle | Fonctionnement observé dans le code | Limitation |
|:---|:---|:---|
| Authentification et rôles | L’API et l’AdminAPI configurent l’authentification Microsoft Entra ID. L’AdminAPI exige le rôle d’administrateur par sa politique de repli. | L’authentification confirme l’identité de la personne connectée; elle n’établit pas une base juridique, un avis de confidentialité ou les droits de la personne concernée. |
| Identité du locataire et du profil | Les profils sont adressés au moyen de l’identité du locataire et de l’objet, et l’application vérifie les données du profil avant les modifications. | L’organisation devrait tester l’autorisation de tous les points de terminaison et vérifier qu’il est impossible de remplacer les revendications de locataire ou d’objet. |
| Suppression d’un compte | L’AdminAPI supprime le contenu privé, les relations du catalogue, les caches de l’éditeur et des examens, les projets de révision et le profil. | Le code ne démontre pas une suppression complète des traces de transactions, données Application Insights, sauvegardes, archives, systèmes des fournisseurs ou enregistrements du fournisseur d’identité. Il s’agit d’une opération d’administration et non d’un processus complet de demande d’exercice des droits. |
| Protection de l’authentification | Les clés de protection des données peuvent être partagées entre plusieurs instances Web. Les fichiers du cache MSAL ont un comportement d’expiration et sont identifiés par un hachage de la clé du cache. | Les permissions des fichiers et répertoires, le chiffrement au repos, les sauvegardes et la cohérence entre instances doivent être vérifiés dans le déploiement. |
| Protections du navigateur | Les en-têtes de sécurité comprennent CSP, HSTS, des politiques de référent et de permissions. Les requêtes authentifiées par témoin qui modifient l’état utilisent des vérifications d’origine identique dans `JbtiEvolution.OraklLearn.Security\Middlewares\AzureAdAuthenticationMiddleware.cs`. | Ces mesures renforcent la sécurité; elles ne remplacent pas la gouvernance de la vie privée ni les procédures de gestion des incidents. Le contrôle CSRF doit être testé avec l’architecture de proxy inverse déployée. |
| Réduction des abus et du SSRF | La limitation de débit renvoie des réponses 429. Le téléchargement d’images valide les URL, les schémas et ports autorisés, les adresses réseau résolues, le type et la taille de la réponse. | Ces contrôles réduisent certains vecteurs d’attaque, mais ne définissent pas la conservation ni la licéité du traitement. |
| Concurrence et historique d’audit | Les modifications de profil utilisent des ETags et conservent les événements liés aux changements d’activation, d’identité et de crédits. | Un historique d’événements peut lui-même être un renseignement personnel et nécessite des règles de finalité, d’accès et de conservation. |

## Évaluation des exigences

Le statut ci-dessous signifie « démontré par le dépôt examiné » et non « légalement conforme ».

| Exigence | Statut issu de la revue du code | Explication et validation requise |
|:---|:---:|:---|
| Savoir quelles données personnelles sont traitées | **Partiel** | Le code révèle les profils, identifiants, contenus, transactions, traces, caches et données de télémétrie, mais il n’existe pas d’inventaire unique faisant autorité ni de registre des activités de traitement. |
| Définir une finalité pour chaque utilisation | **Non démontré** | Les utilisations techniques sont visibles, mais le dépôt n’établit pas la finalité juridique ou commerciale de chaque champ, trace, appel d’IA ou événement de télémétrie. |
| Base juridique et consentement | **Non démontré** | Le consentement d’authentification Entra/OIDC n’est pas automatiquement une base juridique du RGPD ni un consentement valide au sens de la Loi 25. Les bases juridiques, le texte du consentement, son retrait et les preuves doivent être conçus séparément de la configuration d’authentification. |
| Transparence et avis de confidentialité | **Partiel** | `JbtiEvolution.OraklLearn.API\wwwroot\about.html` contient une brève déclaration de confidentialité, mais la revue n’a pas trouvé d’avis complet couvrant tous les destinataires, finalités, périodes de conservation, droits, transferts et traitements par l’IA. |
| Minimisation des données | **Partiel / à revoir** | Le système conserve des identifiants dans les transactions et traces et peut traiter des invites ou contenus fournis par les utilisateurs. Il faut confirmer que chaque champ journalisé est nécessaire et caviarder les invites, jetons, secrets et données personnelles inutiles. |
| Exactitude et rectification | **Partiel** | L’AdminAPI peut modifier les noms et champs de compte, mais aucun processus clair de rectification par la personne concernée n’a été trouvé pour toutes les copies, traces, données dérivées et enregistrements des fournisseurs. |
| Accès et portabilité | **Non démontré** | L’AdminAPI peut lire les profils et les traces pour les administrateurs, mais aucun processus vérifié de demande d’exercice des droits n’a été trouvé pour authentifier une demande, rechercher tous les stockages et retourner un export complet, intelligible et structuré. |
| Suppression et effacement | **Partiel** | L’opération de suppression par un administrateur retire plusieurs stockages actifs. Le dépôt ne prouve pas la suppression des traces de transactions, de la télémétrie, des archives, des sauvegardes, des caches et des fournisseurs en aval, et ne documente pas les exceptions ni les vérifications. |
| Limitation de la conservation | **Non démontré** | L’expiration du cache MSAL est implémentée, mais aucune politique complète de conservation et de purge automatisée des profils, événements, transactions, traces, données de télémétrie, archives et sauvegardes n’a été trouvée. |
| Sécurité du traitement | **Partiel** | L’authentification, l’autorisation, les témoins, les en-têtes, la limitation de débit et les défenses SSRF existent. La sécurité en production dépend également de la gestion des secrets, de l’isolation réseau, des permissions des clés, du chiffrement, de la surveillance, des correctifs et de la configuration du déploiement. |
| Gouvernance des fournisseurs et sous-traitants | **Non démontré** | Le code appelle des services liés à Azure et OpenAI, mais les contrats fournisseurs, instructions de traitement, sous-traitants ultérieurs, mécanismes de transfert et engagements de suppression ne peuvent pas être établis à partir du code source. |
| Analyse d’impact relative à la vie privée | **Non démontré** | La génération par IA, les données d’identité, le stockage infonuagique, l’accès interservices et l’accès administrateur aux traces devraient faire l’objet d’une évaluation des risques. Aucune analyse d’impact complétée n’a été identifiée dans le dépôt. |
| Réponse aux incidents | **Non démontré** | Les journaux et les traces facilitent les enquêtes, mais aucune procédure documentée n’a été trouvée pour l’évaluation des incidents, les décisions, les notifications, les communications au régulateur et les communications aux personnes concernées. |
| Protection de la vie privée dès la conception et responsabilité démontrable | **Partiel** | Certains paramètres de protection existent par défaut, mais l’organisation doit documenter ses décisions, essais, approbations, dates de révision et preuves de fonctionnement des contrôles en production. |

## Questions opérationnelles importantes

### Les fichiers de transaction sont-ils encore nécessaires après le traitement?

Oui, le code utilise les données de transaction pendant l’exécution d’un travail et après sa soumission pour signaler son état et ses résultats. Le générateur écrit des instantanés de transaction dans le stockage de traçage, et les contrôleurs API lisent l’état des transactions pour retourner l’état ou les détails. L’AdminAPI peut également récupérer un fichier JSON de trace. Par conséquent, supprimer les fichiers de transaction immédiatement après le traitement pourrait interrompre l’affichage de l’état, les diagnostics, le soutien et certaines opérations d’audit.

Cela ne signifie pas qu’ils peuvent être conservés indéfiniment. L’organisation devrait distinguer :

- l’état à court terme nécessaire pour terminer et afficher un travail;
- les journaux opérationnels limités nécessaires au dépannage et à la sécurité;
- les dossiers métier qui doivent être conservés pour une raison définie;
- le contenu ou les invites qui devraient être supprimés ou anonymisés plus tôt.

Pour chaque catégorie, il faut définir un responsable, une finalité, une durée maximale de conservation, les rôles autorisés, le processus de suppression, le traitement des archives et sauvegardes ainsi qu’un test démontrant la suppression. La revue du code n’a pas trouvé de politique automatisée complète de conservation des traces de transactions.

Les conteneurs Blob `transaction-working` et `transaction-tracing` devraient être associés à une règle de gestion du cycle de vie Azure Blob Storage afin de supprimer automatiquement les fichiers plus anciens que la période retenue. Une conservation d’environ **30 jours** est recommandée comme point de départ, puisque ces fichiers servent principalement aux investigations et au débogage; la durée finale doit toutefois être confirmée selon les besoins opérationnels, légaux et de soutien. Consultez la documentation Microsoft sur la [configuration d’une politique de gestion du cycle de vie Azure Blob Storage](https://learn.microsoft.com/en-us/azure/storage/blobs/lifecycle-management-policy-configure) et sur les [politiques qui suppriment les blobs](https://learn.microsoft.com/en-us/azure/storage/blobs/lifecycle-management-policy-delete). Vérifiez également la configuration de la suppression réversible (soft delete), car un blob supprimé par une politique de cycle de vie peut rester récupérable pendant la période de rétention de la suppression réversible.

### La suppression d’un profil supprime-t-elle tous les renseignements personnels?

Ce n’est pas démontré. Le processus de suppression de l’AdminAPI retire d’importants stockages actifs liés au profil, mais les traces de transactions, les données Application Insights, les caches de fichiers, les sauvegardes, les archives ou corbeilles Azure Storage, les enregistrements des fournisseurs d’IA et les enregistrements Entra ID sont des systèmes ou domaines de conservation distincts. Un processus d’exercice des droits doit supprimer chaque copie restante ou documenter la raison juridique de sa conservation.

### Les en-têtes de sécurité et l’authentification sont-ils suffisants?

Non. Ils contribuent à protéger la confidentialité et l’intégrité, ce qui soutient les obligations de sécurité du RGPD et de la Loi 25. La conformité exige également des finalités, de la transparence, la gestion des droits, la conservation, la gouvernance des fournisseurs, la gestion des incidents et la responsabilité démontrable.

## Plan de correction recommandé

### Priorité 0 — avant de considérer le système comme conforme à la vie privée

1. Nommer et publier le responsable ou le point de contact de la protection des renseignements personnels de l’organisation.
2. Construire un inventaire des données et un registre des activités de traitement pour l’API, l’AdminAPI, le générateur, l’indexeur, Azure Blob, Service Bus, Application Insights, Entra ID, les fournisseurs OpenAI ou d’inférence et les sauvegardes.
3. Rédiger un avis complet de confidentialité dans l’interface utilisateur et la documentation de déploiement. Expliquer les données d’identité, le contenu ou les invites, le traitement par l’IA, les destinataires, les lieux ou transferts, la conservation, les droits et les moyens de contact.
4. Définir et implémenter une matrice de conservation pour les profils, événements, contenus utilisateur, transactions, traces, journaux, Application Insights, caches de jetons, archives et sauvegardes.
5. Implémenter un processus contrôlé d’accès, d’exportation, de rectification et de suppression. Il doit rechercher tous les stockages pertinents, vérifier l’identité, enregistrer la demande, appliquer l’autorisation et produire un résultat vérifiable.
6. Réaliser une analyse d’impact relative à la vie privée et une revue juridique pour les traitements par l’IA, les services infonuagiques, les traitements transfrontaliers et les accès administrateurs.

### Priorité 1 — réduire l’exposition et améliorer les preuves

1. Caviarder les invites, contenus générés, jetons, en-têtes d’autorisation et identifiants inutiles des traces et de la télémétrie.
2. Restreindre et auditer le point de terminaison de traces de l’AdminAPI; définir la durée pendant laquelle les traces restent disponibles.
3. Vérifier l’accès selon le principe du moindre privilège aux conteneurs Blob, aux répertoires de cache, aux clés de protection des données, aux journaux et aux sauvegardes.
4. Documenter les ententes avec les sous-traitants, les sous-traitants ultérieurs, les mesures de protection des transferts internationaux et les obligations de suppression.
5. Ajouter des tests automatisés pour l’isolation des locataires, la propriété des profils, les demandes d’exercice des droits, la fin de purge et le traitement des archives ou sauvegardes.
6. Ajouter un registre des incidents et un guide de réponse comprenant les points de décision et les délais de notification du Québec et du RGPD.

### Priorité 2 — responsabilité continue

1. Réviser l’inventaire et la politique de conservation lorsqu’une fonctionnalité, un fournisseur, un modèle ou un emplacement de stockage change, et au minimum selon une fréquence définie.
2. Tester la restauration et la suppression ensemble afin que les sauvegardes restaurées ne recréent pas silencieusement des renseignements personnels supprimés.
3. Surveiller l’accès aux profils, aux traces et aux fonctions administratives.
4. Former les administrateurs et le personnel de soutien, puis réviser périodiquement les permissions.

## Références au code examiné

- [Configuration de l’API](JbtiEvolution.OraklLearn.API/appsettings.json)
- [Configuration de l’AdminAPI](JbtiEvolution.OraklLearn.AdminAPI/appsettings.json)
- [Démarrage de l’API](JbtiEvolution.OraklLearn.API/Program.cs)
- [Démarrage de l’AdminAPI](JbtiEvolution.OraklLearn.AdminAPI/Program.cs)
- [Opérations sur les profils et opérations administrateur](JbtiEvolution.OraklLearn.AdminAPI/Controllers/UserProfilesController.cs)
- [Champs d’identité des transactions](JbtiEvolution.OraklLearn.Types/Transactions/TransactionBase.cs)
- [Persistance des traces de transactions](JbtiEvolution.OraklLearn.Generator.Host/Processing/_framework/MessageProcessorBase.cs)
- [Cache MSAL stocké dans des fichiers](JbtiEvolution.OraklLearn.Security/Caching/FileDistributedCache.cs)
- [Authentification et vérification d’origine liée à la protection CSRF](JbtiEvolution.OraklLearn.Security/Middlewares/AzureAdAuthenticationMiddleware.cs)
- [En-têtes de sécurité des réponses](JbtiEvolution.OraklLearn.Security/Middlewares/SecurityHeadersMiddleware.cs)
- [Limitation de débit](JbtiEvolution.OraklLearn.Security/Middlewares/ApiRateLimitMiddleware.cs)
- [Utilitaire de stockage Azure Blob](JbtiEvolution.OraklLearn.Connectors.AzureBlob/Helpers/BlobStorageHelper.cs)
- [Client OpenAI et d’inférence](JbtiEvolution.OraklLearn.OpenAI/OpenAIClient.cs)
- [Texte public existant sur la vie privée](JbtiEvolution.OraklLearn.API/wwwroot/about.html)

## Références juridiques officielles

- [Règlement (UE) 2016/679 — RGPD, EUR-Lex](https://eur-lex.europa.eu/legal-content/EN/ALL/?uri=celex:32016R0679)
- [Loi québécoise sur la protection des renseignements personnels dans le secteur privé — P-39.1](https://www.legisquebec.gouv.qc.ca/en/document/cs/P-39.1.pdf)
- [Règlement québécois sur les incidents de confidentialité](https://www.legisquebec.gouv.qc.ca/en/document/cr/A-2.1%2C%20r.%203.1/)

Les textes officiels doivent être vérifiés selon les faits et la version applicables à l’organisation. Un avocat spécialisé en protection de la vie privée ou un professionnel de la protection des renseignements personnels qualifié devrait valider l’interprétation finale et les contrôles de production.
