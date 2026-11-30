const financeGroups = [
  {
    titleKey: "costingCredit",
    fields: [
      { name: "minimum", titleKey: "costingMinimum", source: "costing" }
    ]
  },
  {
    titleKey: "costingBook",
    fields: [
      { name: "finetune", titleKey: "costingFinetune", source: "costing" },
      { name: "imageBook", titleKey: "costingImageBook", source: "costing" },
      { name: "bookStructure", titleKey: "costingBookStructure", source: "costing" },
      { name: "deepStructure", titleKey: "costingDeepStructure", source: "costing" }
    ]
  },
  {
    titleKey: "costingSection",
    fields: [
      { name: "sectionText", titleKey: "costingSectionText", source: "costing" },
      { name: "sectionAudio", titleKey: "costingSectionAudio", source: "costing" },
      { name: "sectionQuiz", titleKey: "costingSectionQuiz", source: "costing" }
    ]
  },
  {
    titleKey: "costingChapter",
    fields: [
      { name: "chapterImage", titleKey: "costingChapterImage", source: "costing" },
      { name: "chapterTextBase", titleKey: "costingChapterTextBase", source: "costing" },
      { name: "chapterTextLevel", titleKey: "costingChapterTextLevel", helpKey: "costingChapterTextLevelHelp", source: "costing" },
      { name: "chapterAudioBase", titleKey: "costingChapterAudioBase", source: "costing" },
      { name: "chapterAudioLevel", titleKey: "costingChapterAudioLevel", helpKey: "costingChapterAudioLevelHelp", source: "costing" }
    ]
  },
  {
    titleKey: "costingExam",
    fields: [
      { name: "examChapter", titleKey: "costingExamChapter", source: "costing" },
      { name: "exam25Questions", titleKey: "costingExam25Questions", source: "costing" }
    ]
  }
];

const costingFields = financeGroups
  .flatMap((group) => group.fields)
  .filter((field) => field.source === "costing")
  .map((field) => field.name);

/** Renders the finance form section. */
function renderFinance(finance, showCredits = true) {
  const costing = finance?.costing || {};
  const hasCosting = Boolean(finance?.costing);

  return el("section", { className: "card", id: "financeSection" }, [
    el("div", { className: "card-header" }, [
      el("h2", {}, t("finance")),
      toggleField(t("costing"), "costingEnabled", hasCosting)
    ]),
    el("div", { className: "card-body finance-groups" }, [
      showCredits ? el("div", { className: "finance-base" }, [
        field(t("creditsAvailable"), input("credits", finance?.credits ?? 0, "0", "number", {
          min: "0",
          step: "1"
        }))
      ]) : null,
      el("div", { className: "costing-options", "data-costing-options": "true", hidden: hasCosting ? null : "hidden" },
        [
          financeGroups.map((group) => renderFinanceGroup(group, finance, costing)),
          renderFinanceCostingExamples(costing)
        ]
      )
    ])
  ]);
}

/** Renders one finance costing group. */
function renderFinanceGroup(group, finance, costing) {
  return el("fieldset", { className: "finance-group" }, [
    el("legend", {}, t(group.titleKey)),
    el("div", { className: "finance-grid" }, group.fields.map((fieldConfig) => renderFinanceField(fieldConfig, finance, costing)))
  ]);
}

/** Renders one finance costing field. */
function renderFinanceField(fieldConfig, finance, costing) {
  const node = field(
    t(fieldConfig.titleKey),
    decimalInput(`costing.${fieldConfig.name}`, finance?.costing ? costing[fieldConfig.name] ?? 0 : "")
  );

  if (fieldConfig.helpKey) {
    node.append(el("small", { className: "finance-help" }, t(fieldConfig.helpKey)));
  }

  return node;
}

/** Reads one numeric costing value for examples. */
function costingNumber(costing, name) {
  const value = Number(costing?.[name]);
  return Number.isFinite(value) ? value : 0;
}

/** Formats a costing example amount. */
function formatCostingExampleValue(value) {
  return new Intl.NumberFormat(lang === "fr" ? "fr-CA" : "en-CA", {
    maximumFractionDigits: 2
  }).format(value);
}

/** Builds one visible costing example row. */
function renderFinanceCostingExample(title, formula) {
  return el("li", {}, [
    el("strong", { className: "costing-example-title" }, title),
    el("span", { className: "costing-example-formula" }, formula)
  ]);
}

/** Renders processor calculation examples for costing values. */
function renderFinanceCostingExamples(costing) {
  const amount = (value) => formatCostingExampleValue(value);
  const cost = (name) => costingNumber(costing, name);
  const charged = (value) => Math.ceil(Math.max(cost("minimum"), value));
  const sectionCount = 4;
  const chapterCount = 10;
  const verbosity = 3;
  const examChapters = 8;
  const examQuestions = 60;
  const examBlocks = Math.ceil(examQuestions / 25);
  const sectionTextTotal = sectionCount * cost("sectionText");
  const sectionAudioTotal = sectionCount * cost("sectionAudio");
  const sectionQuizTotal = sectionCount * cost("sectionQuiz");
  const chapterTextUnit = cost("chapterTextBase") + ((verbosity - 1) * cost("chapterTextLevel"));
  const chapterTextTotal = chapterCount * chapterTextUnit;
  const chapterAudioUnit = cost("chapterAudioBase") + ((verbosity - 1) * cost("chapterAudioLevel"));
  const chapterAudioTotal = chapterCount * chapterAudioUnit;
  const chapterImageTotal = chapterCount * cost("chapterImage");
  const bookSubtotal = cost("imageBook") + sectionTextTotal + sectionAudioTotal + sectionQuizTotal + chapterTextTotal + chapterAudioTotal + chapterImageTotal;
  const bookTotal = charged(bookSubtotal);
  const examChapterTotal = Math.ceil(cost("examChapter") * examChapters);
  const examBlockTotal = Math.ceil(cost("exam25Questions") * examBlocks);
  const examTotal = charged(examChapterTotal + examBlockTotal);
  const examples = [
    {
      title: t("costingExampleMinimumTitle"),
      formula: t("costingExampleFixedText", {
        name: t("costingFinetune"),
        cost: amount(charged(cost("finetune")))
      })
    },
    {
      title: t("costingExampleBookTitle"),
      formula: t("costingExampleStructureText", {
        structureCost: amount(charged(cost("bookStructure"))),
        deepStructureCost: amount(charged(cost("deepStructure")))
      })
    },
    {
      title: t("costingExampleDeepBookTitle"),
      formula: t("costingExampleSectionText", {
        count: sectionCount,
        cost: amount(cost("sectionText")),
        total: amount(sectionTextTotal)
      })
    },
    {
      title: t("costingExampleChapterTextTitle"),
      formula: t("costingExampleChapterText", {
        count: chapterCount,
        base: amount(cost("chapterTextBase")),
        level: verbosity,
        levelCost: amount(cost("chapterTextLevel")),
        unit: amount(chapterTextUnit),
        total: amount(chapterTextTotal)
      })
    },
    {
      title: t("costingExampleChapterMediaTitle"),
      formula: t("costingExampleBookTotalText", {
        subtotal: amount(bookSubtotal),
        minimum: amount(cost("minimum")),
        total: amount(bookTotal)
      })
    },
    {
      title: t("costingExampleExamTitle"),
      formula: t("costingExampleExamText", {
        chapters: examChapters,
        chapterTotal: amount(examChapterTotal),
        questions: examQuestions,
        blocks: examBlocks,
        blockTotal: amount(examBlockTotal),
        total: amount(examTotal)
      })
    }
  ];

  return el("section", { className: "costing-examples" }, [
    el("h3", {}, t("costingExamplesTitle")),
    el("p", {}, t("costingExamplesIntro")),
    el("ol", {}, examples.map((example) => renderFinanceCostingExample(example.title, example.formula)))
  ]);
}

/** Reads the finance DTO from form data. */
function readFinance(formData) {
  const costingEnabled = formData.get("costingEnabled") === "on";
  const rawCosting = costingFields.map((name) => [
    name,
    String(formData.get(`costing.${name}`) ?? "").trim()
  ]);

  return {
    credits: Number(formData.get("credits") || 0),
    costing: costingEnabled
      ? Object.fromEntries(rawCosting.map(([name, value]) => [name, Number(value || 0)]))
      : null
  };
}

/** Updates costing validation when the costing section is toggled. */
function updateCostingValidationVisibility(isEnabled) {
  costingFields.forEach((name) => {
    const fieldName = `costing.${name}`;
    if (isEnabled) updateValidationErrorFor(fieldName);
    else delete state.validationErrors[fieldName];
  });
  applyValidationErrors(app);
}
