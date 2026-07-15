import { useState } from 'react'
import type { FormEvent } from 'react'
import type { ArticleSearchCriteria } from '../types/article'

interface ArticleSearchBarProps {
  isSearching: boolean
  onSearch: (criteria: ArticleSearchCriteria) => void
}

export function ArticleSearchBar({
  isSearching,
  onSearch,
}: ArticleSearchBarProps) {
  const [name, setName] = useState('')
  const [ean, setEan] = useState('')
  const [articleType, setArticleType] = useState('')

  function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSearch({
      name,
      ean,
      articleType:
        articleType === 'FoodArticle' || articleType === 'NonFoodArticle'
          ? articleType
          : undefined,
    })
  }

  function handleReset() {
    setName('')
    setEan('')
    setArticleType('')
    onSearch({})
  }

  return (
    <form
      className="mb-5 border border-gray-200 bg-white p-4 shadow-sm"
      onSubmit={handleSubmit}
    >
      <div className="grid gap-4 md:grid-cols-[1fr_1fr_12rem_auto] md:items-end">
        <div>
          <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="search-name">
            Nom
          </label>
          <input
            className="w-full rounded border border-gray-300 px-3 py-2 text-sm outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
            id="search-name"
            onChange={(event) => setName(event.target.value)}
            placeholder="Rechercher par nom"
            type="search"
            value={name}
          />
        </div>

        <div>
          <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="search-ean">
            EAN
          </label>
          <input
            className="w-full rounded border border-gray-300 px-3 py-2 font-mono text-sm outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
            id="search-ean"
            inputMode="numeric"
            maxLength={13}
            onChange={(event) => setEan(event.target.value)}
            placeholder="Code EAN"
            type="search"
            value={ean}
          />
        </div>

        <div>
          <label className="mb-1.5 block text-sm font-medium text-gray-700" htmlFor="search-type">
            Type d'article
          </label>
          <select
            className="w-full rounded border border-gray-300 bg-white px-3 py-2 text-sm outline-none focus:border-emerald-700 focus:ring-2 focus:ring-emerald-100"
            id="search-type"
            onChange={(event) => setArticleType(event.target.value)}
            value={articleType}
          >
            <option value="">Tous</option>
            <option value="FoodArticle">Alimentaire</option>
            <option value="NonFoodArticle">Non alimentaire</option>
          </select>
        </div>

        <div className="flex gap-2">
          <button
            className="rounded bg-gray-900 px-4 py-2 text-sm font-medium text-white hover:bg-gray-700 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-gray-900 disabled:opacity-60"
            disabled={isSearching}
            type="submit"
          >
            Rechercher
          </button>
          <button
            className="rounded border border-gray-300 bg-white px-3 py-2 text-sm font-medium text-gray-700 hover:bg-gray-100 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-gray-700 disabled:opacity-60"
            disabled={isSearching}
            onClick={handleReset}
            type="button"
          >
            Effacer
          </button>
        </div>
      </div>
    </form>
  )
}
