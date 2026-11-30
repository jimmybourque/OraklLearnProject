# Analyse de la solution existante

## Portée de l’analyse

L’analyse statique a couvert la solution Visual Studio, les 20 projets C# présents sur disque dont 19 inclus dans la solution, les contrôleurs HTTP, les modèles, les traitements asynchrones, les connecteurs, les moteurs de rendu, les pages JavaScript du portail et de l’administration, les configurations, les fichiers de déploiement et les 33 pages Markdown du répertoire _WIKI.

Le dépôt contient notamment 485 fichiers C#, 131 fichiers JavaScript, 49 feuilles de style et 24 pages HTML, hors dépendances frontales et sorties de compilation. Aucun projet ni fichier de tests automatisés n’a été repéré.

## Carte de la solution

![Architecture actuelle de la solution](assets/architecture-actuelle.svg)

| Projet | Responsabilité observée |
|---|---|
| JbtiEvolution.OraklLearn.API | API utilisateur, portail Web, orchestration des demandes, collection, édition, lecture et révision |
| JbtiEvolution.OraklLearn.AdminAPI | API et portail d’administration des profils, finances, collections, traces et catalogue |
| JbtiEvolution.OraklLearn.Generator.Host | Hôte de traitements Service Bus, sélection des processeurs, limites, reprise de verrou et idempotence |
| JbtiEvolution.OraklLearn.Generator | Génération et transformation des livres, examens, images, audio et indicateurs de qualité |
| JbtiEvolution.OraklLearn.Indexer | Publication, dépublication, relations de profils et contrôle périodique de l’intégrité |
| JbtiEvolution.OraklLearn.Catalog | Catalogue en mémoire et recherche lexicale pondérée |
| JbtiEvolution.OraklLearn.Catalog.Dto | Contrats de recherche du catalogue |
| JbtiEvolution.OraklLearn.Types | Modèles, transactions, messages, configuration et contrats communs |
| JbtiEvolution.OraklLearn.Core | primitives partagées, transport de messages, validation et utilitaires |
| JbtiEvolution.OraklLearn.Instance.Core | verrous distribués et état des instances |
| JbtiEvolution.OraklLearn.RevisionProject.Core | projets de révision, sessions, recommandations et algorithme GRAD |
| JbtiEvolution.OraklLearn.Inference | interfaces des capacités d’inférence |
| JbtiEvolution.OraklLearn.OpenAI | implémentation OpenAI des chats, images, audio, transcription et modération |
| JbtiEvolution.OraklLearn.Connectors.AzureBlob | persistance JSON et fichiers dans Azure Blob avec ETag et SAS |
| JbtiEvolution.OraklLearn.Renderers.Html | rendu HTML |
| JbtiEvolution.OraklLearn.Renderers.Markdown | rendu Markdown |
| JbtiEvolution.OraklLearn.Renderers.Pdf | rendu PDF |
| JbtiEvolution.OraklLearn.Security | authentification, autorisation, en-têtes, CORS, limites de débit et garde de téléchargement |
| ConsoleApp1 | utilitaire de préparation du dictionnaire de mentions |

Le projet ConsoleApp existe également sur disque sans être inclus dans la solution. Le répertoire JbtiEvolution.OraklLearn.DAL.Memory est vide.

## Fonctions déjà offertes

### Création de contenu

- Raffinement d’un sujet et génération d’une structure de livre.
- Génération d’un livre complet, incluant texte, images, audio, synchronisation audio, quiz, références et PDF.
- Approfondissement ou régénération d’un livre.
- Génération d’examens couvrant onze types de questions.
- Révision assistée du texte : orthographe, restructuration, expansion, réécriture et ajustement du ton.
- Mesure d’indicateurs de qualité et production d’exemples.

### Édition et diffusion

- Éditeurs de livres et d’examens avec sauvegarde de session.
- Contrôle de concurrence optimiste par version et ETag.
- Collection personnelle, publication et dépublication dans un catalogue.
- Lecture Web, audio synchronisé et téléchargement PDF.
- Recherche de livres et d’examens par mots-clés.

### Apprentissage

- Création de projets de révision à partir d’examens.
- Sessions de questions adaptatives.
- Distribution GRAD fondée sur des compartiments de maîtrise.
- Recommandations de chapitres à revoir ou à maîtriser.

### Exploitation

- Authentification OpenID et profils utilisateurs.
- Gestion des crédits, coûts par opération et historique d’événements.
- Traitements asynchrones par files Service Bus rapides, modérées et lentes.
- Transactions persistées dans Blob Storage, journalisation et traces.
- Idempotence durable des messages et contrôle d’âge des transactions.
- Vérification planifiée de l’intégrité des profils, livres, examens et index.
- Protections contre l’injection de consignes, sorties Markdown dangereuses, SSRF et abus de débit.

## Architecture fonctionnelle actuelle

Une demande de génération est validée par l’API, enregistrée comme transaction dans Azure Blob Storage, puis publiée dans une file Service Bus. Un hôte de génération sélectionne le processeur à partir du schéma du message, exécute le traitement et met à jour la transaction. Le navigateur interroge un point d’état propre à l’opération jusqu’à la fin.

Les livres, examens, profils, projets de révision, transactions et index sont des documents JSON ou des fichiers dans Blob Storage. L’indexeur maintient les index du catalogue. Le catalogue charge ces index en mémoire et applique un score lexical fondé sur les titres, résumés, étiquettes, chapitres et codes Soundex.

## Forces à préserver

- Architecture modulaire et séparation claire entre API, travailleurs, indexeur, catalogue, inférence et rendu.
- Ajout de traitements facilité par les contrats message, transaction et processeur.
- Faible coût d’exploitation grâce à la persistance sans base de données.
- Modèles riches pour les livres, examens et projets de révision.
- Mécanismes existants de sécurité, d’ETag, de verrou distribué et d’idempotence.
- Interfaces de rendu et d’inférence déjà propices à l’extension.

## Limites fonctionnelles observées

| Domaine | Limite actuelle | Conséquence |
|---|---|---|
| Cycle éditorial | La sauvegarde remplace la version courante du livre ou de l’examen | Pas de comparaison, restauration ni audit éditorial |
| Traitements | Chaque écran interroge son propre état de transaction | Un utilisateur ne possède pas de vue globale de ses travaux |
| Paramétrage | Plusieurs préférences de génération sont conservées dans le navigateur | Partage et réutilisation difficiles entre appareils et utilisateurs |
| Entrées | L’import est essentiellement limité aux images | Impossible de convertir un document existant en livre structuré |
| Sources | Les références sont bibliographiques et les DataSources sont documentées comme non publiées | Les affirmations ne sont pas reliées à des preuves vérifiables |
| Catalogue | Recherche lexicale limitée aux dix meilleurs résultats, sans filtre ni pagination | Découverte faible lorsque le catalogue grandit |
| Révision | GRAD adapte les questions, mais ne calcule pas de prochaine échéance | Pas de plan quotidien ni de calendrier de révision |
| Diffusion | PDF, HTML et Markdown sont disponibles | Pas de format standard pour liseuses ou plateforme LMS |
| Administration | Les traces et profils sont consultables individuellement | Peu de visibilité consolidée sur files, délais, erreurs et coûts |
| Collaboration | Le contenu appartient à un profil et l’édition est individuelle | Pas de commentaire, assignation ou approbation avant publication |
| Inférence | Les interfaces sont abstraites, mais l’hôte construit directement OpenAIClient | Pas de repli fournisseur ni d’optimisation automatique coût/qualité |
| Qualité logicielle | Aucun test automatisé repéré | Risque accru lors de l’ajout de fonctionnalités transversales |

## Principes utilisés pour les recommandations

1. Réutiliser Azure Blob Storage, Service Bus, les ETag et les transactions avant d’introduire une nouvelle infrastructure.
2. Étendre les modèles et points d’API existants sans casser les contrats actuels.
3. Livrer un produit minimal mesurable, puis activer les variantes plus coûteuses.
4. Conserver les contrôles de sécurité et de modération sur tout nouveau contenu non fiable.
5. Ajouter des tests ciblés à chaque nouveau composant, même si la base actuelle n’en possède pas.

La liste priorisée des recommandations est disponible dans [INDEX-SUGGESTIONS.md](INDEX-SUGGESTIONS.md).
