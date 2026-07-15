import { ArticleList } from './components/ArticleList'

function App() {
  return (
    <main className="min-h-screen">
      <header className="border-b border-gray-200 bg-white">
        <div className="mx-auto max-w-7xl px-4 py-5 sm:px-6 lg:px-8">
          <h1 className="text-xl font-semibold text-gray-950">
            Gestion de stock
          </h1>
        </div>
      </header>

      <div className="mx-auto max-w-7xl px-4 py-8 sm:px-6 lg:px-8">
        <ArticleList />
      </div>
    </main>
  )
}

export default App
