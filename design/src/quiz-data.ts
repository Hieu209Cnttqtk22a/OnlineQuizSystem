export type Question = { stem: string; options: string[]; key: number }
export type Quiz = { id: string; owner: string; title: string; subject: string; status: 'Draft' | 'Published'; updated: number; questions: Question[] }
export type Attempt = { id: string; quiz: string; student: string; status: 'In Progress' | 'Submitted' | 'Graded'; answers: Record<number, number>; date: number; correct: number; total: number }

export const accounts = [
  { id: 'maya', name: 'Maya Chen', initials: 'MC', role: 'Teacher' },
  { id: 'alex', name: 'Alex Rivera', initials: 'AR', role: 'Student' },
  { id: 'jordan', name: 'Jordan Lee', initials: 'JL', role: 'Student' },
] as const
export type Account = typeof accounts[number]
const q = (stem: string, a: string, b: string, c: string, d: string, key: number): Question => ({ stem, options: [a, b, c, d], key })
const biology = [
  q('Which organelle produces most of the ATP in a eukaryotic cell?', 'Nucleus', 'Mitochondrion', 'Golgi apparatus', 'Ribosome', 1),
  q('What structure controls the movement of substances into and out of a cell?', 'Cell membrane', 'Nucleolus', 'Cytoplasm', 'Vacuole', 0),
  q('Which structure is where proteins are assembled?', 'Lysosome', 'Chloroplast', 'Ribosome', 'Cell wall', 2),
  q('What do plant cells use to capture light energy?', 'Centrioles', 'Chloroplasts', 'Mitochondria', 'Golgi vesicles', 1),
  q('What is the primary function of the nucleus?', 'Store water', 'Break down waste', 'Transport lipids', 'Store genetic information', 3),
]
const algebra = [
  q('Solve for x: 2x + 5 = 13.', '3', '4', '6', '9', 1),
  q('What is the slope of y = 3x − 2?', '−2', '−3', '2', '3', 3),
  q('Simplify 3(x + 2) − x.', '2x + 6', '2x + 2', '3x + 6', '4x + 6', 0),
  q('Which expression is equivalent to x² − 9?', '(x − 9)(x + 1)', '(x − 3)²', '(x − 3)(x + 3)', '(x + 3)²', 2),
  q('What is the y-intercept of y = −2x + 7?', '−2', '2', '5', '7', 3),
]
const history = [
  q('What term describes the transition to machine-based manufacturing?', 'Industrial Revolution', 'Age of Exploration', 'Scientific Revolution', 'Renaissance', 0),
  q('Which mode of transport expanded rapidly with steam power?', 'Air travel', 'Railways', 'Motorcycles', 'Electric trams', 1),
  q('Which industry mechanized early in Britain?', 'Aviation', 'Photography', 'Textiles', 'Telecommunications', 2),
]
const literature = [
  q('What is a recurring image or idea in a text called?', 'Setting', 'Motif', 'Climax', 'Dialogue', 1),
  q('Which literary device gives human traits to nonhuman things?', 'Alliteration', 'Irony', 'Personification', 'Hyperbole', 2),
]
const daysAgo = (n: number) => Date.now() - n * 86400000
export const seedQuizzes: Quiz[] = [
  { id: 'cell', owner: 'maya', title: 'Cell Biology Fundamentals', subject: 'Biology', status: 'Published', updated: daysAgo(4), questions: biology },
  { id: 'algebra', owner: 'maya', title: 'Algebra: Expressions & Equations', subject: 'Mathematics', status: 'Published', updated: daysAgo(7), questions: algebra },
  { id: 'industry', owner: 'maya', title: 'The Industrial Revolution', subject: 'History', status: 'Draft', updated: daysAgo(8), questions: history },
  { id: 'literature', owner: 'maya', title: 'Literary Devices & Techniques', subject: 'English', status: 'Draft', updated: daysAgo(10), questions: literature },
]
export const seedAttempts: Attempt[] = [
  ['cell', 'alex', [1, 0, 2, 1, 2], 1],
  ['algebra', 'jordan', [1, 3, 0, 2, 3], 1.5],
  ['cell', 'jordan', [1, 0, 2, 1, 3], 2],
  ['algebra', 'alex', [1, 0, 0, 2, 1], 2.5],
  ['cell', 'alex', [1, 2, 2, 1, 2], 3],
].map(([quiz, student, answers, days], i) => {
  const questions = seedQuizzes.find(item => item.id === quiz)!.questions
  const choices = answers as number[]
  return { id: `sample-${i}`, quiz: quiz as string, student: student as string, status: 'Graded', answers: Object.fromEntries(choices.entries()), date: daysAgo(days as number), correct: questions.filter((item, j) => choices[j] === item.key).length, total: questions.length }
})
