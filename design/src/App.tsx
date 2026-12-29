import { useEffect, useRef, useState } from 'react'
import type { FormEvent, ReactNode } from 'react'
import { accounts, seedAttempts, seedQuizzes } from './quiz-data'
import type { Account, Attempt, Question, Quiz } from './quiz-data'

const icons = {
  logo: 'M3 5.5C7 4 9 4.5 12 7v13c-3-2.5-5-3-9-1.5z M21 5.5C17 4 15 4.5 12 7v13c3-2.5 5-3 9-1.5z',
  grid: 'M4 4h6v6H4z M14 4h6v6h-6z M4 14h6v6H4z M14 14h6v6h-6z',
  chart: 'M4 4v16h16 M8 16v-4 M13 16V8 M18 16V5',
  list: 'M8 5h12 M8 12h12 M8 19h12 M4 5h.01 M4 12h.01 M4 19h.01',
  history: 'M3 12a9 9 0 1 1 2.6 6.4 M3 5v7h7 M12 8v4l3 2',
  file: 'M14 3H6a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V9z M14 3v6h6 M8 13h8 M8 17h5',
  check: 'm5 12 4 4L19 6',
  verified: 'M8 3h8l5 5v8l-5 5H8l-5-5V8z m0 9 3 3 5-6',
  pen: 'm13 6 5 5 M4 20l1-5L16 4a2 2 0 0 1 3 0l1 1a2 2 0 0 1 0 3L9 19z',
  people: 'M17 21v-2a4 4 0 0 0-4-4H7a4 4 0 0 0-4 4v2 M7 7a3 3 0 1 0 6 0 3 3 0 1 0-6 0 M16 4a3 3 0 0 1 0 6 M21 21v-2a4 4 0 0 0-3-4',
  plus: 'M12 5v14 M5 12h14',
  search: 'M4 10.5a6.5 6.5 0 1 0 13 0 6.5 6.5 0 1 0-13 0 M16 16l4 4',
  arrow: 'M4 12h15 m-6-6 6 6-6 6',
  back: 'M20 12H5 m6-6-6 6 6 6',
  chevron: 'm9 6 6 6-6 6',
  down: 'm6 9 6 6 6-6',
  exit: 'M10 4H5v16h5 m4-12 4 4-4 4 M8 12h10',
  flask: 'M9 3h6 M10 3v7l-6 9a1 1 0 0 0 1 2h14a1 1 0 0 0 1-2l-6-9V3 M8 15h8',
  lock: 'M6 10h12a2 2 0 0 1 2 2v7a2 2 0 0 1-2 2H6a2 2 0 0 1-2-2v-7a2 2 0 0 1 2-2z M8 10V7a4 4 0 0 1 8 0v3',
  info: 'M3 12a9 9 0 1 0 18 0 9 9 0 1 0-18 0 M12 11v5 M12 8h.01',
}

type IconName = keyof typeof icons
function Icon({ name, size = 20 }: { name: IconName; size?: number }) {
  return <svg aria-hidden="true" width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round" className="shrink-0"><path d={icons[name]} /></svg>
}
const panel = 'rounded-2xl border border-line bg-white shadow-[0_2px_5px_#19352704]'
const control = 'min-h-11 rounded-lg border border-line bg-white px-3 py-2 text-sm text-ink placeholder:text-muted'
const primary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-lg bg-pine px-4 py-2 text-sm font-bold text-white hover:bg-[#23604a] disabled:cursor-not-allowed disabled:bg-[#506158]'
const secondary = 'inline-flex min-h-11 items-center justify-center gap-2 rounded-lg border border-line bg-white px-4 py-2 text-sm font-bold text-ink hover:bg-[#edf4ee]'
const label = 'text-sm font-bold text-ink'
const titleClass = 'font-display text-3xl font-extrabold tracking-[-.045em] sm:text-4xl'
const letters = ['A', 'B', 'C', 'D']
const date = (time: number) => new Intl.DateTimeFormat('en', { dateStyle: 'medium' }).format(time)
const percent = (attempt: Attempt) => (100 * attempt.correct / attempt.total).toFixed(2) + '%'
const defaultRoute = (a: Account) => a.role === 'Teacher' ? '/Teacher/Quizzes' : '/Student/Quizzes'
const go = (path: string) => { window.location.hash = path }
const link = (path: string) => `#${path}`

function useLocal<T,>(key: string, fallback: T) {
  const [value, setValue] = useState<T>(() => {
    try { const raw = localStorage.getItem(key); return raw ? JSON.parse(raw) as T : fallback } catch { return fallback }
  })
  useEffect(() => { try { localStorage.setItem(key, JSON.stringify(value)) } catch { /* Memory-only fallback. */ } }, [key, value])
  return [value, setValue] as const
}

function Brand() {
  return <div className="flex items-center gap-3"><span className="grid size-10 place-items-center rounded-[11px] bg-pine text-white"><Icon name="logo" size={22} /></span><div><div className="font-display text-[21px] leading-tight font-extrabold tracking-[-.055em]">Quizroom<span className="text-[#387a60]">.</span></div><div className="text-xs font-medium text-muted">Classroom assessment</div></div></div>
}

function Badge({ status }: { status: Quiz['status'] | Attempt['status'] }) {
  const color = status === 'Draft' ? 'bg-[#fff1d8] text-[#77500e]' : status === 'In Progress' ? 'bg-[#e7efff] text-[#29488a]' : 'bg-[#e1f3e7] text-[#22583d]'
  return <span className={`inline-flex items-center gap-1.5 rounded-full px-2.5 py-1 text-xs font-bold whitespace-nowrap ${color}`}><span className="size-1.5 rounded-full bg-current" />{status}</span>
}

function Artwork() {
  return <svg aria-hidden="true" viewBox="0 0 425 230" className="pointer-events-none absolute right-0 bottom-0 hidden h-full w-[47%] lg:block" fill="none">
    <defs><pattern id="pin-grid" width="15" height="15" patternUnits="userSpaceOnUse"><circle cx="2" cy="2" r="1" fill="#73a38b" fillOpacity=".36" /></pattern></defs>
    <path d="M150 0h275v230H105z" fill="url(#pin-grid)" />
    <circle cx="274" cy="123" r="98" fill="#d1e8d7" />
    <circle cx="274" cy="123" r="85" stroke="#a4c8b3" />
    <circle cx="274" cy="123" r="112" stroke="#a4c8b3" strokeDasharray="4 7" />
    <path d="M169 141c27 21 116 19 173-17s68-65 58-71-24-4-37 1" stroke="#6b9e82" strokeWidth="1.2" strokeDasharray="4 6" />
    <g transform="translate(213 31) rotate(10 62 83)">
      <rect x="4" y="7" width="124" height="165" rx="15" fill="#a9cbb6" />
      <rect width="124" height="165" rx="15" fill="#fbfdf9" stroke="#52856b" strokeWidth="1.5" />
      <rect x="35" y="-8" width="54" height="23" rx="7" fill="#245b45" />
      <path d="M54 2h17" stroke="#9fccb0" strokeWidth="2" strokeLinecap="round" />
      {[39, 73, 107].map((y, i) => <g key={y}><rect x="17" y={y} width="19" height="19" rx="5" fill={i === 2 ? '#edf3ed' : '#d6efdd'} stroke={i === 2 ? '#d5e2d8' : '#84b594'} />{i !== 2 && <path d={`m22 ${y + 10} 3 3 6-7`} stroke="#346a50" strokeWidth="1.75" strokeLinecap="round" strokeLinejoin="round" />}<path d={`M46 ${y + 6}h53 m-53 8h35`} stroke="#aac6b1" strokeWidth="2.5" strokeLinecap="round" /></g>)}
    </g>
    <g transform="translate(167 132) rotate(-12)"><rect width="44" height="44" rx="12" fill="#f9fcf8" stroke="#8db9a0" /><path d="m13 22 6 6 12-13" stroke="#24634a" strokeWidth="2.5" strokeLinecap="round" strokeLinejoin="round" /></g>
    <g transform="translate(342 138) rotate(12)"><rect width="54" height="50" rx="12" fill="#245b45" /><path d="M15 34V25m12 9V18m12 16V11" stroke="#d1eed9" strokeWidth="4" strokeLinecap="round" /></g>
    <path d="M366 30v22m-11-11h22 M150 70v14m-7-7h14" stroke="#497f63" strokeWidth="1.5" strokeLinecap="round" />
    <circle cx="179" cy="53" r="4" fill="#6ba788" /><circle cx="375" cy="109" r="3" fill="#6ba788" />
  </svg>
}

function Stat({ icon, value, caption, tint }: { icon: IconName; value: string | number; caption: string; tint: string }) {
  return <div className={`${panel} flex min-w-0 items-center gap-3 p-4 xl:gap-4 xl:p-5`}><span className={`grid size-11 shrink-0 place-items-center rounded-xl ${tint}`}><Icon name={icon} /></span><div className="min-w-0"><div className="font-display text-[25px] leading-tight font-extrabold tracking-tight">{value}</div><div className="mt-1 text-sm font-medium text-muted">{caption}</div></div></div>
}

function Empty({ heading, description, children }: { heading: string; description: string; children?: ReactNode }) {
  return <div className="grid justify-items-center gap-3 px-5 py-12 text-center"><span className="grid size-12 place-items-center rounded-xl bg-[#e9f2e9] text-pine"><Icon name="file" /></span><h3 className="font-display text-lg font-extrabold">{heading}</h3><p className="max-w-sm text-sm text-muted">{description}</p>{children}</div>
}

function PageHeading({ eyebrow, title, subtitle, action }: { eyebrow?: string; title: string; subtitle: string; action?: ReactNode }) {
  return <div className="flex flex-wrap items-end justify-between gap-4">{<div className="min-w-0"><div className="mb-2 text-sm font-bold text-pine">{eyebrow}</div><h1 className={`${titleClass} break-words`}>{title}</h1><p className="mt-2 text-sm leading-6 text-muted">{subtitle}</p></div>}{action}</div>
}

function Login({ onLogin }: { onLogin: (a: Account) => void }) {
  const [username, setUsername] = useState('')
  const [password, setPassword] = useState('')
  const [error, setError] = useState('')
  function submit(e: FormEvent) {
    e.preventDefault()
    const found = accounts.find(a => a.id === username.trim().toLowerCase())
    if (!found || password !== 'demo123') { setError('The username or password is incorrect.'); return }
    onLogin(found)
  }
  return <main id="main" className="mx-auto grid min-h-dvh max-w-6xl gap-10 px-5 py-8 sm:px-9 lg:grid-cols-2 lg:items-center">
    <div className="lg:py-12"><Brand /><div className="relative mt-10 overflow-hidden rounded-3xl border border-[#d3e6d8] bg-[#e6f2e7] p-7 lg:p-9"><div className="relative z-10"><p className="text-sm font-bold tracking-wider text-pine uppercase">Classroom assessment</p><h1 className="mt-4 font-display text-4xl font-extrabold tracking-tight sm:text-5xl">One room.<br />Better quizzes.</h1><p className="mt-4 max-w-sm text-sm leading-6 text-muted">Build assessments, take quizzes, and see results in one place.</p></div><div className="relative -mx-8 mt-2 hidden h-56 lg:block"><Artwork /></div></div></div>
    <div className={`${panel} p-6 sm:p-9`}><h2 className="font-display text-3xl font-extrabold tracking-tight">Sign in</h2><p className="mt-2 text-sm text-muted">Choose a demo account or enter its credentials below.</p>
      <form onSubmit={submit} className="mt-6 grid gap-4">
        {error && <p role="alert" className="rounded-lg bg-[#fce9e5] p-3 text-sm font-semibold text-[#8f301d]">{error}</p>}
        <label className={`grid gap-2 ${label}`}>Username<input className={control} required value={username} onChange={e => setUsername(e.target.value)} autoComplete="username" /></label>
        <label className={`grid gap-2 ${label}`}>Password<input className={control} required type="password" value={password} onChange={e => setPassword(e.target.value)} autoComplete="current-password" /></label>
        <button className={primary}>Sign in <Icon name="arrow" size={17} /></button>
      </form>
      <div className="mt-6 border-t border-line pt-5"><p className="text-sm font-bold">Demo accounts</p><p className="mt-1 text-sm text-muted">Shared demo password: <code className="font-semibold text-pine">demo123</code></p><div className="mt-3 grid gap-2">{accounts.map(a => <button key={a.id} type="button" aria-label={`Fill credentials for ${a.name}`} className={`${secondary} justify-between text-left`} onClick={() => { setUsername(a.id); setPassword('demo123'); setError('') }}><span>{a.name} <span className="font-normal text-muted">· {a.id}</span></span><span className="text-xs text-pine">{a.role}</span></button>)}</div></div>
      <p className="mt-5 text-sm text-muted">Prototype only. Data stays in this browser.</p>
    </div>
  </main>
}

function TeacherHome({ account, quizzes, attempts }: { account: Account; quizzes: Quiz[]; attempts: Attempt[] }) {
  const [filter, setFilter] = useState('All quizzes')
  const [search, setSearch] = useState('')
  const shown = quizzes.filter(q => (filter === 'All quizzes' || q.status === filter) && `${q.title} ${q.subject}`.toLowerCase().includes(search.trim().toLowerCase()))
  const published = quizzes.filter(q => q.status === 'Published').length
  return <>
    <section className="relative isolate overflow-hidden rounded-[20px] border border-[#d5e7d8] bg-[#e6f2e7] px-6 py-7 sm:px-8 sm:py-8">
      <Artwork />
      <div className="relative z-10 lg:max-w-[58%]">
        <span className="inline-flex items-center gap-2 rounded-full border border-[#b8d6c2] bg-[#f3faf2] px-3 py-1 text-xs font-bold tracking-[.085em] text-pine uppercase"><span className="size-1.5 rounded-full bg-[#408362]" />Teacher workspace</span>
        <h1 className="mt-3 font-display text-[clamp(1.8rem,4vw,2.65rem)] leading-tight font-extrabold tracking-[-.055em]">Welcome back, {account.name.split(' ')[0]}.</h1>
        <p className="mt-2 max-w-md text-sm leading-6 text-muted sm:text-[15px]">Create quizzes, publish them to your class, and see how your students are doing.</p>
        <a href={link('/Teacher/Quizzes/Create')} className={`${primary} mt-5`}><Icon name="plus" size={18} /> Create quiz</a>
      </div>
    </section>
    <section aria-label="Quiz overview" className="mt-5 grid grid-cols-2 gap-3 lg:grid-cols-4 lg:gap-4">
      <Stat icon="file" value={quizzes.length} caption="Total quizzes" tint="bg-[#e8f2ec] text-[#2a604a]" />
      <Stat icon="verified" value={published} caption="Published" tint="bg-[#e3f4e7] text-[#286340]" />
      <Stat icon="pen" value={quizzes.length - published} caption="Draft quizzes" tint="bg-[#fff2d9] text-[#785414]" />
      <Stat icon="people" value={attempts.length} caption="Student attempts" tint="bg-[#e9eefb] text-[#405e8d]" />
    </section>
    <section className={`${panel} mt-6 overflow-hidden`} aria-labelledby="quiz-list">
      <div className="flex flex-wrap items-end justify-between gap-4 p-5 sm:px-6"><div><h2 id="quiz-list" className="font-display text-[23px] font-extrabold tracking-[-.035em]">My quizzes</h2><p className="mt-1 text-sm text-muted">Manage your drafts and published assessments.</p></div><label className="relative w-full sm:w-60"><span className="absolute left-3 top-3 text-muted"><Icon name="search" size={18} /></span><input aria-label="Search quizzes" className={`${control} w-full pl-9`} type="search" placeholder="Search quizzes…" value={search} onChange={e => setSearch(e.target.value)} /></label></div>
      <div className="flex flex-wrap gap-2 border-b border-line px-5 pb-3 sm:px-6" aria-label="Filter quizzes">{['All quizzes', 'Published', 'Draft'].map((item, i) => <button key={item} type="button" aria-pressed={filter === item} onClick={() => setFilter(item)} className={`flex min-h-11 items-center gap-2 rounded-lg px-3 text-sm font-bold ${filter === item ? 'bg-[#e6f2e8] text-pine' : 'text-muted hover:bg-[#f1f5f1]'}`}>{item}<span className="rounded-full bg-[#edf2ed] px-1.5 text-xs text-muted">{[quizzes.length, published, quizzes.length - published][i]}</span></button>)}</div>
      {shown.length === 0 ? <Empty heading="No quizzes found" description="Try a different search or choose another status." /> : <table className="w-full text-left text-sm"><thead className="bg-[#f5f8f4] text-muted"><tr><th scope="col" className="px-4 py-3 font-semibold sm:px-6">Quiz title</th><th scope="col" className="p-2 font-semibold">Status</th><th scope="col" className="hidden p-2 font-semibold sm:table-cell">Questions</th><th scope="col" className="hidden p-2 font-semibold lg:table-cell">Last updated</th><th scope="col" className="pr-4 text-right font-semibold sm:pr-6">Action</th></tr></thead><tbody className="divide-y divide-line">
        {shown.map(q => <tr key={q.id} className="hover:bg-[#f8faf7]"><th scope="row" className="px-4 py-2.5 sm:px-6"><a className="flex min-h-11 items-center gap-3 hover:underline" href={link(`/Teacher/${q.status === 'Draft' ? 'Edit' : 'View'}/${q.id}`)}><span className={`hidden size-9 shrink-0 place-items-center rounded-lg sm:grid ${q.status === 'Draft' ? 'bg-[#faf1e0] text-[#79571c]' : 'bg-[#e9f3ec] text-pine'}`}><Icon name="file" size={17} /></span><span className="break-words font-bold">{q.title}<span className="mt-0.5 block text-sm font-normal text-muted">{q.subject}</span></span></a></th><td className="p-2"><Badge status={q.status} /></td><td className="hidden p-2 text-muted sm:table-cell">{q.questions.length}</td><td className="hidden p-2 whitespace-nowrap text-muted lg:table-cell">{date(q.updated)}</td><td className="pr-3 text-right sm:pr-5"><a href={link(`/Teacher/${q.status === 'Draft' ? 'Edit' : 'Results'}/${q.id}`)} className="inline-flex min-h-11 items-center gap-1 rounded-lg px-2 font-bold whitespace-nowrap text-pine hover:bg-[#e9f3ec]" aria-label={`${q.status === 'Draft' ? 'Edit' : 'View results for'} ${q.title}`}>{q.status === 'Draft' ? 'Edit' : 'Results'}<span className="hidden sm:inline"><Icon name="chevron" size={15} /></span></a></td></tr>)}
      </tbody></table>}
    </section>
  </>
}

function Back({ to, children }: { to: string; children: ReactNode }) {
  return <a className="mb-4 inline-flex min-h-11 items-center gap-2 rounded-lg text-sm font-bold text-pine hover:underline" href={link(to)}><Icon name="back" size={17} />{children}</a>
}

function CreateQuiz({ save }: { save: (title: string) => void }) {
  const [name, setName] = useState('')
  const [error, setError] = useState(false)
  return <><Back to="/Teacher/Quizzes">My quizzes</Back><PageHeading title="Create a quiz" subtitle="Start with a title. You can add questions once the draft is saved." /><form className={`${panel} mt-6 max-w-xl p-5 sm:p-7`} onSubmit={e => { e.preventDefault(); if (!name.trim()) { setError(true); return } save(name.trim()) }}><label className={`grid gap-2 ${label}`}>Quiz title<input value={name} onChange={e => { setName(e.target.value); setError(false) }} aria-invalid={error} aria-describedby={error ? 'title-error' : undefined} className={control} placeholder="e.g. Introduction to Ecology" maxLength={120} /></label>{error && <p id="title-error" role="alert" className="mt-2 text-sm font-bold text-[#9b3525]">Enter a quiz title.</p>}<div className="mt-5 flex flex-wrap gap-3"><button className={primary}>Save draft</button><a className={secondary} href={link('/Teacher/Quizzes')}>Cancel</a></div></form></>
}

function QuestionForm({ question, save, cancel }: { question?: Question; save: (q: Question) => void; cancel: () => void }) {
  const [stem, setStem] = useState(question?.stem ?? '')
  const [options, setOptions] = useState(question?.options ?? ['', '', '', ''])
  const [key, setKey] = useState(question?.key ?? -1)
  const [invalid, setInvalid] = useState(false)
  const error = !stem.trim() || options.some(o => !o.trim()) || key < 0
  return <form className={`${panel} scroll-mt-5 p-5 sm:p-6`} onSubmit={e => { e.preventDefault(); if (error) { setInvalid(true); return } save({ stem: stem.trim(), options: options.map(o => o.trim()), key }) }}>
    <h2 className="font-display text-xl font-extrabold">{question ? 'Edit question' : 'New question'}</h2>
    {invalid && error && <p role="alert" className="mt-3 rounded-lg bg-[#fce9e5] p-3 text-sm font-semibold text-[#8f301d]">Enter a question, fill in all four options, and select a correct answer.</p>}
    <label className={`mt-4 grid gap-2 ${label}`}>Question prompt<textarea rows={2} className={control} aria-invalid={invalid && !stem.trim()} value={stem} onChange={e => setStem(e.target.value)} /></label>
    <fieldset className="mt-4 grid gap-2"><legend className="mb-2 text-sm font-bold">Answer choices <span className="font-normal text-muted">· Select the correct answer</span></legend>
      {options.map((value, i) => <div key={i} className="flex items-center gap-2"><label className="grid min-h-11 min-w-11 place-items-center rounded-lg bg-[#edf4ee]"><input type="radio" className="size-4 accent-pine" name="key" aria-label={`Mark option ${letters[i]} correct`} checked={key === i} onChange={() => setKey(i)} /></label><input aria-label={`Option ${letters[i]}`} aria-invalid={invalid && !value.trim()} placeholder={`Option ${letters[i]}`} value={value} onChange={e => setOptions(options.map((o, j) => i === j ? e.target.value : o))} className={`${control} min-w-0 flex-1`} /></div>)}
    </fieldset>
    <div className="mt-5 flex flex-wrap gap-3"><button className={primary}>Save question</button><button type="button" className={secondary} onClick={cancel}>Cancel</button></div>
  </form>
}

function Editor({ quiz, save }: { quiz: Quiz; save: (quiz: Quiz) => void }) {
  const [editing, setEditing] = useState<number | null>(null)
  const form = useRef<HTMLDivElement>(null)
  useEffect(() => { if (editing !== null) form.current?.querySelector('textarea')?.focus() }, [editing])
  const locked = quiz.status === 'Published'
  return <><Back to="/Teacher/Quizzes">My quizzes</Back><PageHeading eyebrow={locked ? 'Published quiz' : 'Quiz editor'} title={quiz.title} subtitle={locked ? 'Published quizzes and their answer keys are locked.' : 'Add four choices and one correct answer to each question.'} action={<Badge status={quiz.status} />} />
    <div className="mt-6 grid max-w-4xl gap-4">
      <div className="flex flex-wrap items-center justify-between gap-3"><h2 className="font-display text-xl font-extrabold">Questions ({quiz.questions.length})</h2>{!locked && <div className="flex flex-wrap gap-2"><button className={secondary} onClick={() => setEditing(-1)}><Icon name="plus" size={17} />Add question</button><a className={primary} href={link(`/Teacher/Publish/${quiz.id}`)}>Review & publish <Icon name="arrow" size={17} /></a></div>}</div>
      {quiz.questions.length === 0 && editing === null && <div className={panel}><Empty heading="No questions yet" description="Add your first multiple-choice question to get this draft ready to publish." /></div>}
      {quiz.questions.map((q, i) => editing === i && !locked ? <div key={i} ref={form}><QuestionForm question={q} cancel={() => setEditing(null)} save={value => { save({ ...quiz, questions: quiz.questions.map((item, idx) => idx === i ? value : item), updated: Date.now() }); setEditing(null) }} /></div> :
        <article className={`${panel} p-5`} key={i}><div className="flex items-start justify-between gap-3"><h3 className="font-bold break-words">{i + 1}. {q.stem}</h3>{!locked && <button className={`${secondary} -mt-1`} aria-label={`Edit question ${i + 1}`} onClick={() => setEditing(i)}><Icon name="pen" size={16} />Edit</button>}</div><ul className="mt-3 grid gap-2 sm:grid-cols-2">{q.options.map((o, j) => <li key={j} className={`flex min-w-0 items-center gap-2 rounded-lg p-2 text-sm ${q.key === j ? 'bg-[#e4f3e8] font-bold text-pine' : 'bg-[#f5f8f4] text-muted'}`}><span className="shrink-0 font-bold">{letters[j]}.</span><span className="min-w-0 flex-1 break-words">{o}</span>{q.key === j && <span aria-label="Correct answer"><Icon name="check" size={16} /></span>}</li>)}</ul></article>)}
      {editing === -1 && !locked && <div ref={form}><QuestionForm cancel={() => setEditing(null)} save={q => { save({ ...quiz, questions: [...quiz.questions, q], updated: Date.now() }); setEditing(null) }} /></div>}
      {locked && <a className={`${secondary} justify-self-start`} href={link(`/Teacher/Results/${quiz.id}`)}>View class results <Icon name="arrow" size={17} /></a>}
    </div></>
}

function Publish({ quiz, publish }: { quiz: Quiz; publish: () => void }) {
  const issues = quiz.questions.flatMap((q, i) => !q.stem.trim() || q.options.length !== 4 || q.options.some(o => !o.trim()) || ![0, 1, 2, 3].includes(q.key) ? [`Complete question ${i + 1} and select its correct answer.`] : [])
  if (!quiz.questions.length) issues.push('Add at least one question before publishing.')
  return <><Back to={`/Teacher/${quiz.status === 'Draft' ? 'Edit' : 'View'}/${quiz.id}`}>Back to quiz</Back><PageHeading title="Review publication" subtitle={quiz.title} /><section className={`${panel} mt-6 grid max-w-2xl gap-4 p-5 sm:p-7`}><div className="flex items-center gap-3"><span className="grid size-11 place-items-center rounded-lg bg-[#e8f2ec] text-pine"><Icon name="lock" /></span><h2 className="font-display text-xl font-extrabold">{quiz.status === 'Published' ? 'Already published' : 'Publish this quiz?'}</h2></div><p className="text-sm leading-6 text-muted">Publishing makes the quiz visible to students. Its questions, choices, and answer keys will be permanently locked. You cannot return it to Draft.</p>
    {quiz.status === 'Draft' && <><div className={`rounded-lg p-3 text-sm ${issues.length ? 'bg-[#fce9e5] text-[#8f301d]' : 'bg-[#e5f3e8] text-pine'}`}>{issues.length ? <ul className="list-inside list-disc">{issues.map(i => <li key={i}>{i}</li>)}</ul> : <span>{quiz.questions.length} {quiz.questions.length === 1 ? 'question is' : 'questions are'} ready to publish.</span>}</div><div className="flex flex-wrap gap-3"><button className={primary} disabled={issues.length > 0} onClick={publish}>Confirm publication</button><a className={secondary} href={link(`/Teacher/Edit/${quiz.id}`)}>Cancel</a></div></>}
  </section></>
}

function Catalog({ quizzes, attempts, student, start }: { quizzes: Quiz[]; attempts: Attempt[]; student: string; start: (q: Quiz) => void }) {
  return <><PageHeading eyebrow="Student workspace" title="Quiz catalog" subtitle="Choose a published quiz and get your score as soon as you submit." action={<a className={secondary} href={link('/Student/History')}><Icon name="history" size={18} />My history</a>} /><div className="mt-6 grid gap-4 sm:grid-cols-2 xl:grid-cols-3">{quizzes.map(q => {
    const active = attempts.some(a => a.quiz === q.id && a.student === student && a.status === 'In Progress')
    return <article key={q.id} className={`${panel} flex flex-col p-5`}><div className="flex items-center justify-between gap-2"><span className="grid size-11 place-items-center rounded-lg bg-[#e8f2ec] text-pine"><Icon name={q.subject === 'Biology' ? 'flask' : 'file'} /></span>{active && <Badge status="In Progress" />}</div><div className="mt-4 text-sm font-semibold text-pine">{q.subject}</div><h2 className="mt-1 font-display text-xl font-extrabold break-words">{q.title}</h2><p className="mt-2 mb-4 text-sm text-muted">{q.questions.length} {q.questions.length === 1 ? 'question' : 'questions'} · Multiple choice</p><button className={`${primary} mt-auto self-start`} onClick={() => start(q)}>{active ? 'Resume quiz' : 'Start quiz'} <Icon name="arrow" size={17} /></button></article>
  })}{!quizzes.length && <div className={`${panel} col-span-full`}><Empty heading="No quizzes available" description="Published quizzes will appear here when your teacher shares them." /></div>}</div></>
}

function TakeQuiz({ quiz, attempt, answer, submit }: { quiz: Omit<Quiz, 'questions'> & { questions: Omit<Question, 'key'>[] }; attempt: Attempt; answer: (index: number, value: number) => void; submit: () => void }) {
  const done = Object.keys(attempt.answers).length
  return <><Back to="/Student/Quizzes">Quiz catalog</Back><PageHeading eyebrow={quiz.subject} title={quiz.title} subtitle="Choose one answer for each question. Unanswered questions count as incorrect." action={<Badge status="In Progress" />} /><form className="mt-6 grid max-w-4xl gap-4" onSubmit={e => { e.preventDefault(); submit() }}><div className={`${panel} p-4`}><div className="mb-2 text-sm font-bold">{done} of {quiz.questions.length} answered</div><progress aria-label="Questions answered" className="block h-2 w-full accent-pine" max={quiz.questions.length} value={done} /></div>
    {quiz.questions.map((q, i) => <div key={i} className={`${panel} p-5`}><fieldset><legend className="mb-3 font-bold break-words">{i + 1}. {q.stem}</legend><div className="grid gap-2">{q.options.map((option, j) => <label key={j} className={`flex min-h-11 cursor-pointer items-center gap-3 rounded-lg border px-3 py-2 text-sm ${attempt.answers[i] === j ? 'border-[#72a68a] bg-[#e6f2e8]' : 'border-line hover:bg-[#f4f8f3]'}`}><input type="radio" name={`question-${i}`} className="size-4 shrink-0 accent-pine" checked={attempt.answers[i] === j} onChange={() => answer(i, j)} /><strong>{letters[j]}.</strong><span className="min-w-0 break-words">{option}</span></label>)}</div></fieldset></div>)}
    <button className={`${primary} justify-self-start`} type="submit">Submit answers <Icon name="arrow" size={17} /></button></form></>
}

function Score({ attempt, quiz }: { attempt: Attempt; quiz: Quiz }) {
  return <><Back to="/Student/Quizzes">Quiz catalog</Back><section className={`${panel} grid max-w-2xl justify-items-center gap-4 p-7 text-center sm:p-10`}><span className="grid size-14 place-items-center rounded-2xl bg-[#e5f3e8] text-pine"><Icon name="verified" size={27} /></span><Badge status={attempt.status} /><h1 className={titleClass}>Quiz result</h1><p className="break-words text-muted">{quiz.title}</p><div className="font-display text-5xl font-extrabold tracking-tight text-pine">{percent(attempt)}</div><p className="text-muted">{attempt.correct} of {attempt.total} answers correct · {date(attempt.date)}</p><a className={primary} href={link('/Student/History')}>View my history <Icon name="arrow" size={17} /></a></section></>
}

function Results({ attempts, quizzes, student, quiz }: { attempts: Attempt[]; quizzes: Quiz[]; student?: boolean; quiz?: Quiz }) {
  const mean = attempts.length ? `${(attempts.reduce((sum, a) => sum + Number.parseFloat(percent(a)), 0) / attempts.length).toFixed(2)}%` : '—'
  return <>
    {quiz && <Back to="/Teacher/Results">Class results</Back>}
    <PageHeading eyebrow={student ? 'Student workspace' : 'Teacher workspace'} title={student ? 'My history' : quiz?.title ?? 'Class results'} subtitle={student ? 'Review your graded attempts, newest first.' : 'Review every graded attempt, including repeat submissions.'} />
    {!student && <div className="mt-5 grid gap-3 sm:grid-cols-2"><Stat icon="people" value={attempts.length} caption="Graded attempts" tint="bg-[#e9eefb] text-[#405e8d]" /><Stat icon="chart" value={mean} caption="Average score" tint="bg-[#e8f2ec] text-pine" /></div>}
    {!student && <label className={`mt-5 grid max-w-sm gap-2 ${label}`}>Filter by quiz<select className={control} value={quiz?.id ?? ''} onChange={e => go(e.target.value ? `/Teacher/Results/${e.target.value}` : '/Teacher/Results')}><option value="">All published quizzes</option>{quizzes.filter(q => q.status === 'Published').map(q => <option key={q.id} value={q.id}>{q.title}</option>)}</select></label>}
    <section className={`${panel} mt-5 overflow-hidden`} aria-label={student ? 'Attempt history' : 'Graded class attempts'}>{!attempts.length ? <Empty heading="No graded attempts yet" description={student ? 'Take a quiz to see your score and submission history here.' : 'Student scores will appear here after submission.'} /> :
      <table className="w-full text-left text-sm"><thead className="bg-[#f2f6f1] text-muted"><tr><th scope="col" className="px-3 py-3 sm:px-5">{student ? 'Quiz' : 'Student'}</th>{!student && !quiz && <th scope="col" className="hidden px-2 py-3 sm:table-cell">Quiz</th>}<th scope="col" className="px-2 py-3">Correct / total</th><th scope="col" className="px-2 py-3">Score</th><th scope="col" className="hidden px-2 py-3 md:table-cell">Submitted</th>{student && <th scope="col" className="px-2 py-3"><span className="sr-only">Result</span></th>}</tr></thead><tbody className="divide-y divide-line">
        {attempts.map(a => {
          const q = quizzes.find(q => q.id === a.quiz)
          const person = accounts.find(p => p.id === a.student)
          return <tr key={a.id}><th scope="row" className="px-3 py-3 break-words sm:px-5">{student ? q?.title : person?.name}<span className="mt-1 block font-normal text-muted">{student ? <Badge status="Graded" /> : `@${a.student}`}</span>{!student && !quiz && <span className="block font-normal text-muted sm:hidden">{q?.title}</span>}<span className="block font-normal text-muted md:hidden">{date(a.date)}</span></th>{!student && !quiz && <td className="hidden p-2 text-muted sm:table-cell">{q?.title}</td>}<td className="p-2 whitespace-nowrap">{a.correct} / {a.total}</td><td className="p-2 font-bold whitespace-nowrap text-pine">{percent(a)}</td><td className="hidden p-2 whitespace-nowrap text-muted md:table-cell">{date(a.date)}</td>{student && <td className="pr-2"><a className="inline-flex min-h-11 items-center px-1 font-bold text-pine hover:underline" aria-label={`View result for ${q?.title}`} href={link(`/Student/Result/${a.id}`)}>View</a></td>}</tr>
        })}
      </tbody></table>}</section>
  </>
}

export default function App() {
  const [accountId, setAccountId] = useLocal<string | null>('quizroom.account.v1', 'maya')
  const [quizzes, setQuizzes] = useLocal('quizroom.quizzes.v1', seedQuizzes)
  const [attempts, setAttempts] = useLocal('quizroom.attempts.v1', seedAttempts)
  const [hash, setHash] = useState(() => window.location.hash.slice(1))
  const main = useRef<HTMLElement>(null)
  useEffect(() => {
    const change = () => { setHash(window.location.hash.slice(1)); window.scrollTo(0, 0) }
    window.addEventListener('hashchange', change)
    return () => window.removeEventListener('hashchange', change)
  }, [])
  useEffect(() => { if (hash) main.current?.focus() }, [hash])
  const account = accounts.find(a => a.id === accountId)
  if (!account) return <Login onLogin={a => { setAccountId(a.id); go(defaultRoute(a)) }} />
  const teacher = account.role === 'Teacher'
  const route = !hash || hash === '/Account/Login' ? defaultRoute(account) : hash
  const [, area, page, id] = route.split('/')
  const owned = quizzes.filter(q => q.owner === account.id)
  const visible = quizzes.filter(q => q.status === 'Published')
  const related = [...attempts].filter(a => a.status === 'Graded' && (teacher ? owned.some(q => q.id === a.quiz) : a.student === account.id)).sort((a, b) => b.date - a.date)
  const quiz = (teacher ? owned : visible).find(q => q.id === id)
  const myAttempt = (quizId: string) => attempts.find(a => a.quiz === quizId && a.student === account.id && a.status === 'In Progress')
  const draftSave = (q: Quiz) => setQuizzes(items => items.map(item => item.id === q.id && item.owner === account.id && item.status === 'Draft' ? q : item))
  let content: ReactNode
  const denied = (area === 'Teacher' || area === 'Student') && area !== account.role || route === '/Account/AccessDenied'
  const links: { caption: string; href: string; icon: IconName }[] = teacher ? [
    { caption: 'My quizzes', href: '/Teacher/Quizzes', icon: 'grid' }, { caption: 'Class results', href: '/Teacher/Results', icon: 'chart' },
  ] : [{ caption: 'Quiz catalog', href: '/Student/Quizzes', icon: 'grid' }, { caption: 'My history', href: '/Student/History', icon: 'history' }]
  if (denied) content = <div className={panel}><Empty heading="Access denied" description="This page is not available to your demo role."><a className={primary} href={link(defaultRoute(account))}>Return to workspace</a></Empty></div>
  else if (teacher && route === '/Teacher/Quizzes') content = <TeacherHome account={account} quizzes={owned} attempts={related} />
  else if (teacher && route === '/Teacher/Quizzes/Create') content = <CreateQuiz save={title => {
    const id = crypto.randomUUID()
    setQuizzes(items => [{ id, owner: account.id, title, subject: 'General', status: 'Draft', updated: Date.now(), questions: [] }, ...items])
    go(`/Teacher/Edit/${id}`)
  }} />
  else if (teacher && area === 'Teacher' && quiz && ['Edit', 'View'].includes(page)) content = <Editor key={quiz.id} quiz={quiz} save={draftSave} />
  else if (teacher && area === 'Teacher' && quiz && page === 'Publish') content = <Publish quiz={quiz} publish={() => {
    if (quiz.status !== 'Draft' || !quiz.questions.length || quiz.questions.some(q => !q.stem.trim() || q.options.length !== 4 || q.options.some(o => !o.trim()) || ![0, 1, 2, 3].includes(q.key))) return
    draftSave({ ...quiz, status: 'Published', updated: Date.now() })
    go(`/Teacher/View/${quiz.id}`)
  }} />
  else if (teacher && area === 'Teacher' && page === 'Results' && (!id || quiz?.status === 'Published')) content = <Results attempts={quiz ? related.filter(a => a.quiz === quiz.id) : related} quizzes={owned} quiz={quiz} />
  else if (!teacher && route === '/Student/Quizzes') content = <Catalog quizzes={visible} attempts={attempts} student={account.id} start={q => {
    const newId = crypto.randomUUID()
    setAttempts(items => items.some(a => a.quiz === q.id && a.student === account.id && a.status === 'In Progress') ? items : [{ id: newId, quiz: q.id, student: account.id, status: 'In Progress', answers: {}, date: Date.now(), correct: 0, total: q.questions.length }, ...items])
    go(`/Student/Take/${q.id}`)
  }} />
  else if (!teacher && area === 'Student' && page === 'Take' && quiz && myAttempt(quiz.id)) {
    const active = myAttempt(quiz.id)!
    content = <TakeQuiz quiz={{ ...quiz, questions: quiz.questions.map(q => ({ stem: q.stem, options: q.options })) }} attempt={active} answer={(index, value) => {
      setAttempts(items => items.map(a => a.id === active.id && a.status === 'In Progress' ? { ...a, answers: { ...a.answers, [index]: value } } : a))
    }} submit={() => {
      setAttempts(items => items.map(a => {
        if (a.id !== active.id || a.status !== 'In Progress') return a
        const submitted: Attempt = { ...a, status: 'Submitted', date: Date.now() }
        return { ...submitted, status: 'Graded', correct: quiz.questions.filter((q, i) => submitted.answers[i] === q.key).length }
      }))
      go(`/Student/Result/${active.id}`)
    }} />
  } else if (!teacher && route === '/Student/History') content = <Results attempts={related} quizzes={visible} student />
  else if (!teacher && area === 'Student' && page === 'Result') {
    const result = related.find(a => a.id === id)
    const taken = visible.find(q => q.id === result?.quiz)
    if (result && taken) content = <Score attempt={result} quiz={taken} />
  }
  const section = page === 'Results' ? 'Class results' : page === 'History' || page === 'Result' ? 'My history' : links[0].caption
  return <div className="min-h-dvh lg:grid lg:grid-cols-[240px_minmax(0,1fr)] xl:grid-cols-[252px_minmax(0,1fr)]">
    <a href="#main" onClick={e => { e.preventDefault(); main.current?.focus() }} className="sr-only focus:not-sr-only focus:fixed focus:top-2 focus:left-2 focus:z-50 focus:rounded-lg focus:bg-white focus:p-3">Skip to content</a>
    <aside className="flex flex-col border-b border-line bg-white lg:sticky lg:top-0 lg:h-dvh lg:border-r lg:border-b-0">
      <div className="flex items-center justify-between gap-3 px-4 py-4 sm:px-6 lg:px-5 lg:pt-6"><Brand /><button aria-label="Sign out" title="Sign out" className={`${secondary} min-w-11 px-2 lg:hidden`} onClick={() => { setAccountId(null); go('/Account/Login') }}><Icon name="exit" size={18} /></button></div>
      <div className="hidden px-5 pt-6 pb-2 text-xs font-bold tracking-[.12em] text-muted uppercase lg:block">Workspace</div>
      <nav aria-label="Workspace" className="flex flex-wrap gap-1 px-4 pb-3 sm:px-6 lg:grid lg:px-3.5">{links.map(item => <a key={item.href} href={link(item.href)} aria-current={item.caption === section ? 'page' : undefined} className={`flex min-h-11 items-center gap-3 rounded-lg px-3 text-sm font-bold ${item.caption === section ? 'bg-[#e7f2e8] text-pine' : 'text-muted hover:bg-[#f0f5ef]'}`}><Icon name={item.icon} size={19} />{item.caption}</a>)}</nav>
      <div className="mt-auto hidden lg:block"><div className="mx-4 mb-4 rounded-xl border border-[#e0eadf] bg-[#f5f8f3] p-3"><div className="flex items-center gap-2 text-sm font-bold text-pine"><Icon name="flask" size={17} />Demo workspace</div><p className="mt-1.5 text-sm leading-5 text-muted">Changes are saved in this browser only.</p></div><div className="flex items-center gap-2 border-t border-line px-4 py-4"><span className="grid size-9 shrink-0 place-items-center rounded-full bg-[#e5f0e7] text-xs font-bold text-pine">{account.initials}</span><div className="min-w-0 flex-1"><div className="text-sm font-bold">{account.name}</div><div className="text-sm text-muted">{account.role}</div></div><button title="Sign out" aria-label="Sign out" onClick={() => { setAccountId(null); go('/Account/Login') }} className="grid size-11 shrink-0 place-items-center rounded-lg text-muted hover:bg-[#e7f2e8]"><Icon name="exit" size={19} /></button></div></div>
    </aside>
    <div className="min-w-0">
      <header className="flex min-h-[67px] flex-wrap items-center justify-between gap-2 border-b border-line bg-white px-4 py-2.5 sm:px-7 xl:px-9"><div className="flex items-center gap-2 text-sm"><span className="text-muted">Workspace</span><Icon name="chevron" size={14} /><span className="font-bold">{section}</span></div><span className="inline-flex items-center gap-2 rounded-full border border-line bg-[#f8faf7] px-3 py-1.5 text-xs font-bold text-pine"><span className="size-1.5 rounded-full bg-[#408362]" />{account.role} view</span></header>
      <main id="main" ref={main} tabIndex={-1} className="mx-auto max-w-[1370px] px-4 py-5 outline-none sm:px-7 sm:py-7 xl:px-9">
        {content ?? <div className={panel}><Empty heading="Page not found" description="This quiz or attempt is unavailable in your workspace."><a className={primary} href={link(defaultRoute(account))}>Return to workspace</a></Empty></div>}
        <footer className="mt-6 flex flex-wrap justify-between gap-2 border-t border-line py-4 text-sm text-muted"><span>Quizroom · Classroom assessment</span><span>Interactive prototype · Browser-local data</span></footer>
      </main>
    </div>
  </div>
}
